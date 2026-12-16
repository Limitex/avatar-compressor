using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    /// <summary>
    /// Reads each texture back from the GPU through a RenderTexture, then runs the analysis
    /// strategies on thread pool threads.
    /// </summary>
    internal sealed class CpuAnalysisBackend : ITextureAnalysisBackend
    {
        private readonly ITextureComplexityAnalyzer _standardAnalyzer;
        private readonly ITextureComplexityAnalyzer _normalMapAnalyzer;
        private readonly TextureProcessor _processor;

        public CpuAnalysisBackend(
            ITextureComplexityAnalyzer standardAnalyzer,
            ITextureComplexityAnalyzer normalMapAnalyzer,
            TextureProcessor processor
        )
        {
            _standardAnalyzer = standardAnalyzer;
            _normalMapAnalyzer = normalMapAnalyzer;
            _processor = processor;
        }

        /// <summary>
        /// Pixels are read on the main thread one texture at a time and sampled down to the
        /// analysis size right away, so only one full-resolution array is alive at a time.
        /// The strategies then run on the sampled data in parallel, and each work item drops
        /// its data as soon as it has been analyzed.
        /// </summary>
        public Dictionary<Texture2D, float> AnalyzeBatch(
            Dictionary<Texture2D, TextureInfo> textures
        )
        {
            // Object.name cannot be called from the worker threads, so each work item keeps
            // a copy of the texture name for its log messages.
            var workItems = new List<AnalysisWorkItem>();

            var results = new ConcurrentDictionary<Texture2D, float>();

            foreach (var kvp in textures)
            {
                var texture = kvp.Key;
                var info = kvp.Value;

                if (texture == null)
                    continue;

                var pixels = _processor.GetReadablePixelsSingle(texture);

                if (pixels == null || pixels.Length == 0)
                {
                    Debug.LogWarning(
                        $"[Texture Compressor] No pixel data for '{texture.name}', using default analysis"
                    );
                    results[texture] = AnalysisConstants.DefaultComplexityScore;
                    continue;
                }

                var processed = PreprocessPixels(
                    pixels,
                    texture.width,
                    texture.height,
                    info.IsNormalMap
                );

                var analyzer = info.IsNormalMap ? _normalMapAnalyzer : _standardAnalyzer;
                workItems.Add(
                    new AnalysisWorkItem
                    {
                        Texture = texture,
                        TextureName = texture.name,
                        Data = processed,
                        IsNormalMap = info.IsNormalMap,
                        Analyzer = analyzer,
                    }
                );
            }

            // The sampled data of every item is already in memory at this point. The cap
            // limits CPU use and the temporary buffers that running analyses allocate.
            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = System.Math.Min(
                    8,
                    System.Math.Max(1, System.Environment.ProcessorCount / 2)
                ),
            };

            Parallel.ForEach(
                workItems,
                parallelOptions,
                item =>
                {
                    try
                    {
                        float score;
                        if (
                            !item.IsNormalMap
                            && item.Data.OpaqueCount
                                < AnalysisConstants.MinOpaquePixelsForStandardAnalysis
                        )
                        {
                            score =
                                AnalysisConstants.DefaultComplexityScore
                                * AnalysisConstants.SparseTexturePenalty;
                        }
                        else
                        {
                            score = item.Analyzer.Analyze(item.Data).Score;
                        }

                        results[item.Texture] = score;
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning(
                            $"[Texture Compressor] CPU analysis failed for '{item.TextureName}': {e.Message}"
                        );
                        results[item.Texture] = AnalysisConstants.DefaultComplexityScore;
                    }
                    finally
                    {
                        // Drop the sampled data now so the GC can reclaim it while other
                        // items are still being analyzed.
                        item.Data = default;
                    }
                }
            );

            return new Dictionary<Texture2D, float>(results);
        }

        /// <summary>
        /// This is a class so the worker can clear Data on the item stored in the list. A
        /// struct would be copied into the worker, and the list would keep the pixel arrays
        /// alive.
        /// </summary>
        private sealed class AnalysisWorkItem
        {
            public Texture2D Texture;
            public string TextureName;
            public ProcessedPixelData Data;
            public bool IsNormalMap;
            public ITextureComplexityAnalyzer Analyzer;
        }

        /// <summary>
        /// Runs on the main thread right after the readback, so the full-resolution array can
        /// be released before the next texture is read.
        /// </summary>
        private static ProcessedPixelData PreprocessPixels(
            Color[] pixels,
            int width,
            int height,
            bool isNormalMap
        )
        {
            PixelSampler.SampleIfNeeded(
                pixels,
                width,
                height,
                out Color[] sampledPixels,
                out int sampledWidth,
                out int sampledHeight
            );

            int totalSampledPixels = sampledWidth * sampledHeight;

            if (isNormalMap)
            {
                return new ProcessedPixelData
                {
                    OpaquePixels = sampledPixels,
                    Grayscale = AlphaExtractor.ConvertToGrayscale(sampledPixels),
                    Width = sampledWidth,
                    Height = sampledHeight,
                    OpaqueCount = totalSampledPixels,
                    IsNormalMap = true,
                };
            }

            AlphaExtractor.ExtractOpaquePixels(
                sampledPixels,
                sampledWidth,
                sampledHeight,
                out Color[] opaquePixels,
                out float[] grayscale,
                out int opaqueCount
            );

            return new ProcessedPixelData
            {
                OpaquePixels = opaquePixels,
                Grayscale = grayscale,
                Width = sampledWidth,
                Height = sampledHeight,
                OpaqueCount = opaqueCount,
                IsNormalMap = false,
            };
        }
    }
}
