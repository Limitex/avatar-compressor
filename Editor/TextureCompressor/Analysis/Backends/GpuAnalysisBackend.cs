using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace dev.limitex.avatar.compressor.editor.texture
{
    /// <summary>
    /// Runs the analysis kernels on the GPU with each source texture bound directly, so the
    /// full pixel data never comes back to the CPU. The color mean and the block variance
    /// average are read back synchronously between passes, and the final scores come back
    /// through AsyncGPUReadback. Call it from the main thread, because Unity only dispatches
    /// compute shaders there.
    /// </summary>
    internal sealed class GpuAnalysisBackend : ITextureAnalysisBackend
    {
        private const int IntermediateBufferSize = GpuBufferLayout.IntermediateBufferSize;
        private const int ResultBufferSize = GpuBufferLayout.ResultBufferSize;
        private const float FixedPointScale = GpuBufferLayout.FixedPointScale;

        private static readonly uint[] Zeros = new uint[IntermediateBufferSize];

        private readonly ComputeShader _shader;
        private readonly AnalysisStrategyType _strategyType;
        private readonly float _fastWeight;
        private readonly float _highAccuracyWeight;
        private readonly float _perceptualWeight;

        private readonly int _kernelPreprocess;
        private readonly int _kernelSobelGradient;
        private readonly int _kernelSpatialFrequency;
        private readonly int _kernelColorMean;
        private readonly int _kernelColorVariance;
        private readonly int _kernelDctHighFreqRatio;
        private readonly int _kernelGlcmAccumulate;
        private readonly int _kernelGlcmFeatures;
        private readonly int _kernelEntropy;
        private readonly int _kernelEntropyFinalize;
        private readonly int _kernelBlockVariance;
        private readonly int _kernelEdgeDensity;
        private readonly int _kernelDetailDensity;
        private readonly int _kernelNormalMapVariation;
        private readonly int _kernelCombineResults;

        public GpuAnalysisBackend(
            ComputeShader shader,
            AnalysisStrategyType strategyType,
            float fastWeight,
            float highAccuracyWeight,
            float perceptualWeight
        )
        {
            _shader = shader;
            _strategyType = strategyType;
            _fastWeight = fastWeight;
            _highAccuracyWeight = highAccuracyWeight;
            _perceptualWeight = perceptualWeight;

            _kernelPreprocess = FindRequiredKernel(shader, "Preprocess");
            _kernelSobelGradient = FindRequiredKernel(shader, "SobelGradient");
            _kernelSpatialFrequency = FindRequiredKernel(shader, "SpatialFrequency");
            _kernelColorMean = FindRequiredKernel(shader, "ColorMean");
            _kernelColorVariance = FindRequiredKernel(shader, "ColorVariance");
            _kernelDctHighFreqRatio = FindRequiredKernel(shader, "DctHighFreqRatio");
            _kernelGlcmAccumulate = FindRequiredKernel(shader, "GlcmAccumulate");
            _kernelGlcmFeatures = FindRequiredKernel(shader, "GlcmFeatures");
            _kernelEntropy = FindRequiredKernel(shader, "Entropy");
            _kernelEntropyFinalize = FindRequiredKernel(shader, "EntropyFinalize");
            _kernelBlockVariance = FindRequiredKernel(shader, "BlockVariance");
            _kernelEdgeDensity = FindRequiredKernel(shader, "EdgeDensity");
            _kernelDetailDensity = FindRequiredKernel(shader, "DetailDensity");
            _kernelNormalMapVariation = FindRequiredKernel(shader, "NormalMapVariation");
            _kernelCombineResults = FindRequiredKernel(shader, "CombineResults");
        }

        private static int FindRequiredKernel(ComputeShader shader, string name)
        {
            try
            {
                return shader.FindKernel(name);
            }
            catch (System.Exception e)
            {
                throw new System.ArgumentException(
                    $"Required kernel '{name}' not found in compute shader '{shader.name}'",
                    e
                );
            }
        }

        public Dictionary<Texture2D, float> AnalyzeBatch(
            Dictionary<Texture2D, TextureInfo> textures
        )
        {
            var results = new Dictionary<Texture2D, float>();
            var pendingReadbacks =
                new List<(
                    Texture2D Tex,
                    AsyncGPUReadbackRequest Request,
                    ComputeBuffer ResultBuf,
                    ComputeBuffer IntermediateBuf
                )>();

            try
            {
                // Textures are dispatched one at a time because parameters such as _Width
                // and the buffer bindings live on the shared ComputeShader instance. The next
                // texture would overwrite them.
                foreach (var kvp in textures)
                {
                    var texture = kvp.Key;
                    var info = kvp.Value;
                    if (texture == null)
                        continue;

                    var (sampledWidth, sampledHeight) = PixelSampler.CalculateSampledDimensions(
                        texture.width,
                        texture.height
                    );

                    var resultBuffer = new ComputeBuffer(ResultBufferSize, sizeof(float));
                    var intermediateBuffer = new ComputeBuffer(
                        IntermediateBufferSize,
                        sizeof(uint)
                    );

                    try
                    {
                        // sRGB textures are bound directly, because *_SRGB views decode to
                        // linear in hardware, even for Load(). Do not route them through a
                        // Graphics.Blit RenderTexture. A tool that repaints editor GUI during
                        // a build, such as VRCFury showing its progress window in play-mode
                        // builds, can make compute reads of a blit-written RenderTexture
                        // return zeros, while directly bound textures still read correctly.
                        intermediateBuffer.SetData(Zeros);

                        SetSharedParameters(
                            texture,
                            sampledWidth,
                            sampledHeight,
                            info.IsNormalMap,
                            resultBuffer,
                            intermediateBuffer
                        );

                        DispatchAnalysis(info, sampledWidth, sampledHeight, intermediateBuffer);

                        var request = AsyncGPUReadback.Request(resultBuffer);
                        pendingReadbacks.Add((texture, request, resultBuffer, intermediateBuffer));
                    }
                    catch (System.Exception e)
                    {
                        ReleaseBuffer(resultBuffer);
                        ReleaseBuffer(intermediateBuffer);
                        Debug.LogWarning(
                            $"[Texture Compressor] GPU analysis failed for '{texture.name}': {e.Message}"
                        );
                        results[texture] = AnalysisConstants.DefaultComplexityScore;
                    }
                }

                foreach (var pending in pendingReadbacks)
                {
                    pending.Request.WaitForCompletion();

                    if (!pending.Request.hasError)
                    {
                        var data = pending.Request.GetData<float>();
                        results[pending.Tex] = Mathf.Clamp01(data[GpuBufferLayout.ResultIdxScore]);
                    }
                    else
                    {
                        Debug.LogWarning(
                            $"[Texture Compressor] GPU readback failed for '{pending.Tex.name}', using default score"
                        );
                        results[pending.Tex] = AnalysisConstants.DefaultComplexityScore;
                    }
                }
            }
            finally
            {
                foreach (var pending in pendingReadbacks)
                {
                    ReleaseBuffer(pending.ResultBuf);
                    ReleaseBuffer(pending.IntermediateBuf);
                }
            }

            return results;
        }

        private void SetSharedParameters(
            Texture2D texture,
            int sampledWidth,
            int sampledHeight,
            bool isNormalMap,
            ComputeBuffer resultBuffer,
            ComputeBuffer intermediateBuffer
        )
        {
            _shader.SetInt("_Width", sampledWidth);
            _shader.SetInt("_Height", sampledHeight);
            _shader.SetInt("_SourceWidth", texture.width);
            _shader.SetInt("_SourceHeight", texture.height);
            _shader.SetInt("_IsNormalMap", isNormalMap ? 1 : 0);
            _shader.SetInt("_StrategyType", GetStrategyIndex());

            _shader.SetFloat("_FastGradientWeight", AnalysisConstants.FastGradientWeight);
            _shader.SetFloat(
                "_FastSpatialFreqWeight",
                AnalysisConstants.FastSpatialFrequencyWeight
            );
            _shader.SetFloat("_FastColorVarWeight", AnalysisConstants.FastColorVarianceWeight);
            _shader.SetFloat("_GradientLow", AnalysisConstants.GradientPercentileLow);
            _shader.SetFloat("_GradientHigh", AnalysisConstants.GradientPercentileHigh);
            _shader.SetFloat("_SpatialFreqLow", AnalysisConstants.SpatialFreqPercentileLow);
            _shader.SetFloat("_SpatialFreqHigh", AnalysisConstants.SpatialFreqPercentileHigh);
            _shader.SetFloat("_ColorVarLow", AnalysisConstants.ColorVariancePercentileLow);
            _shader.SetFloat("_ColorVarHigh", AnalysisConstants.ColorVariancePercentileHigh);

            _shader.SetFloat("_HighAccDctWeight", AnalysisConstants.HighAccuracyDctWeight);
            _shader.SetFloat(
                "_HighAccContrastWeight",
                AnalysisConstants.HighAccuracyContrastWeight
            );
            _shader.SetFloat(
                "_HighAccHomogeneityWeight",
                AnalysisConstants.HighAccuracyHomogeneityWeight
            );
            _shader.SetFloat("_HighAccEnergyWeight", AnalysisConstants.HighAccuracyEnergyWeight);
            _shader.SetFloat("_HighAccEntropyWeight", AnalysisConstants.HighAccuracyEntropyWeight);
            _shader.SetFloat("_EntropyLow", AnalysisConstants.EntropyPercentileLow);
            _shader.SetFloat("_EntropyHigh", AnalysisConstants.EntropyPercentileHigh);
            _shader.SetFloat("_ContrastLow", AnalysisConstants.ContrastPercentileLow);
            _shader.SetFloat("_ContrastHigh", AnalysisConstants.ContrastPercentileHigh);

            _shader.SetFloat(
                "_PerceptualVarianceWeight",
                AnalysisConstants.PerceptualVarianceWeight
            );
            _shader.SetFloat("_PerceptualEdgeWeight", AnalysisConstants.PerceptualEdgeWeight);
            _shader.SetFloat("_PerceptualDetailWeight", AnalysisConstants.PerceptualDetailWeight);
            _shader.SetFloat("_VarianceLow", AnalysisConstants.VariancePercentileLow);
            _shader.SetFloat("_VarianceHigh", AnalysisConstants.VariancePercentileHigh);
            _shader.SetFloat("_EdgeLow", AnalysisConstants.EdgePercentileLow);
            _shader.SetFloat("_EdgeHigh", AnalysisConstants.EdgePercentileHigh);

            _shader.SetFloat(
                "_NormalMapVariationMultiplier",
                AnalysisConstants.NormalMapVariationMultiplier
            );

            _shader.SetFloat("_CombinedFastWeight", _fastWeight);
            _shader.SetFloat("_CombinedHighAccWeight", _highAccuracyWeight);
            _shader.SetFloat("_CombinedPerceptualWeight", _perceptualWeight);

            int[] allKernels =
            {
                _kernelPreprocess,
                _kernelSobelGradient,
                _kernelSpatialFrequency,
                _kernelColorMean,
                _kernelColorVariance,
                _kernelDctHighFreqRatio,
                _kernelGlcmAccumulate,
                _kernelGlcmFeatures,
                _kernelEntropy,
                _kernelEntropyFinalize,
                _kernelBlockVariance,
                _kernelEdgeDensity,
                _kernelDetailDensity,
                _kernelNormalMapVariation,
                _kernelCombineResults,
            };

            foreach (int kernel in allKernels)
            {
                _shader.SetTexture(kernel, "_InputTexture", texture);
                _shader.SetBuffer(kernel, "_ResultBuffer", resultBuffer);
                _shader.SetBuffer(kernel, "_IntermediateBuffer", intermediateBuffer);
            }
        }

        private void DispatchAnalysis(
            TextureInfo info,
            int width,
            int height,
            ComputeBuffer intermediateBuffer
        )
        {
            int groupsX16 = CeilDiv(width, GpuBufferLayout.ThreadGroupSize);
            int groupsY16 = CeilDiv(height, GpuBufferLayout.ThreadGroupSize);

            _shader.Dispatch(_kernelPreprocess, groupsX16, groupsY16, 1);

            if (info.IsNormalMap)
            {
                int nmGroupsX = CeilDiv(
                    width / AnalysisConstants.NormalMapSampleStep,
                    GpuBufferLayout.ThreadGroupSize
                );
                int nmGroupsY = CeilDiv(
                    height / AnalysisConstants.NormalMapSampleStep,
                    GpuBufferLayout.ThreadGroupSize
                );
                _shader.Dispatch(
                    _kernelNormalMapVariation,
                    Mathf.Max(1, nmGroupsX),
                    Mathf.Max(1, nmGroupsY),
                    1
                );
            }
            else
            {
                bool needsFast =
                    _strategyType == AnalysisStrategyType.Fast
                    || _strategyType == AnalysisStrategyType.Combined;
                bool needsHighAcc =
                    _strategyType == AnalysisStrategyType.HighAccuracy
                    || _strategyType == AnalysisStrategyType.Combined;
                bool needsPerceptual =
                    _strategyType == AnalysisStrategyType.Perceptual
                    || _strategyType == AnalysisStrategyType.Combined;

                if (needsFast)
                {
                    DispatchFastKernels(groupsX16, groupsY16, intermediateBuffer);
                }

                if (needsHighAcc)
                {
                    DispatchHighAccuracyKernels(width, height, groupsX16, groupsY16);
                }

                if (needsPerceptual)
                {
                    DispatchPerceptualKernels(
                        width,
                        height,
                        groupsX16,
                        groupsY16,
                        intermediateBuffer
                    );
                }
            }

            _shader.Dispatch(_kernelCombineResults, 1, 1, 1);
        }

        private void DispatchFastKernels(
            int groupsX16,
            int groupsY16,
            ComputeBuffer intermediateBuffer
        )
        {
            _shader.Dispatch(_kernelSobelGradient, groupsX16, groupsY16, 1);

            _shader.Dispatch(_kernelSpatialFrequency, groupsX16, groupsY16, 1);

            _shader.Dispatch(_kernelColorMean, groupsX16, groupsY16, 1);

            // ColorVariance needs the mean, so read the sums back now. GetData waits for
            // ColorMean to finish on the GPU.
            var colorData = new uint[GpuBufferLayout.ColorMeanFieldCount];
            intermediateBuffer.GetData(
                colorData,
                0,
                GpuBufferLayout.IdxColorSumR,
                GpuBufferLayout.ColorMeanFieldCount
            );
            // The fixed-point sums of R, G and B come first, followed by the pixel count.
            float count = colorData[3];
            if (count > 0)
            {
                float rMean = (colorData[0] / FixedPointScale) / count;
                float gMean = (colorData[1] / FixedPointScale) / count;
                float bMean = (colorData[2] / FixedPointScale) / count;
                _shader.SetFloat("_ColorMeanR", rMean);
                _shader.SetFloat("_ColorMeanG", gMean);
                _shader.SetFloat("_ColorMeanB", bMean);
            }
            else
            {
                _shader.SetFloat("_ColorMeanR", 0f);
                _shader.SetFloat("_ColorMeanG", 0f);
                _shader.SetFloat("_ColorMeanB", 0f);
            }

            _shader.Dispatch(_kernelColorVariance, groupsX16, groupsY16, 1);
        }

        private void DispatchHighAccuracyKernels(
            int width,
            int height,
            int groupsX16,
            int groupsY16
        )
        {
            // One thread group per sampled block. The block step must match blockStep in
            // ImageMath.CalculateDctHighFrequencyRatio.
            int dctBlocksX = width / AnalysisConstants.DctBlockSize;
            int dctBlocksY = height / AnalysisConstants.DctBlockSize;
            if (dctBlocksX > 0 && dctBlocksY > 0)
            {
                int blockStep = Mathf.Max(
                    1,
                    dctBlocksX / AnalysisConstants.DctBlockSamplingDenominator
                );
                _shader.SetInt("_DctBlockStep", blockStep);
                int dispatchX = CeilDiv(dctBlocksX, blockStep);
                int dispatchY = CeilDiv(dctBlocksY, blockStep);
                _shader.Dispatch(_kernelDctHighFreqRatio, dispatchX, dispatchY, 1);
            }

            _shader.Dispatch(_kernelGlcmAccumulate, groupsX16, groupsY16, 1);

            // A single thread group covers the whole matrix.
            _shader.Dispatch(_kernelGlcmFeatures, 1, 1, 1);

            _shader.Dispatch(_kernelEntropy, groupsX16, groupsY16, 1);

            // A single thread group covers the whole histogram.
            _shader.Dispatch(_kernelEntropyFinalize, 1, 1, 1);
        }

        private void DispatchPerceptualKernels(
            int width,
            int height,
            int groupsX16,
            int groupsY16,
            ComputeBuffer intermediateBuffer
        )
        {
            int bvBlocksX = width / AnalysisConstants.PerceptualBlockSize;
            int bvBlocksY = height / AnalysisConstants.PerceptualBlockSize;
            if (bvBlocksX > 0 && bvBlocksY > 0)
            {
                _shader.Dispatch(_kernelBlockVariance, bvBlocksX, bvBlocksY, 1);
            }

            _shader.Dispatch(_kernelEdgeDensity, groupsX16, groupsY16, 1);

            // DetailDensity derives its threshold from the average block variance.
            var blockVarData = new uint[GpuBufferLayout.BlockVarFieldCount];
            intermediateBuffer.GetData(
                blockVarData,
                0,
                GpuBufferLayout.IdxBlockVarSum,
                GpuBufferLayout.BlockVarFieldCount
            );
            // The fixed-point variance sum comes first, followed by the block count.
            float bvCount = blockVarData[1];
            float avgBlockVariance =
                bvCount > 0 ? (blockVarData[0] / FixedPointScale) / bvCount : 0f;
            _shader.SetFloat("_AvgBlockVariance", avgBlockVariance);

            int ddBlocksX = width / AnalysisConstants.DetailDensityBlockSize;
            int ddBlocksY = height / AnalysisConstants.DetailDensityBlockSize;
            if (ddBlocksX > 0 && ddBlocksY > 0)
            {
                _shader.Dispatch(_kernelDetailDensity, ddBlocksX, ddBlocksY, 1);
            }
        }

        /// <summary>
        /// The returned values must match the STRATEGY_* defines in TextureAnalysisCommon.hlsl.
        /// </summary>
        private int GetStrategyIndex()
        {
            switch (_strategyType)
            {
                case AnalysisStrategyType.Fast:
                    return 0;
                case AnalysisStrategyType.HighAccuracy:
                    return 1;
                case AnalysisStrategyType.Perceptual:
                    return 2;
                case AnalysisStrategyType.Combined:
                    return 3;
                default:
                    throw new System.ArgumentOutOfRangeException(
                        nameof(_strategyType),
                        _strategyType,
                        "Unknown analysis strategy type"
                    );
            }
        }

        private static int CeilDiv(int a, int b)
        {
            return (a + b - 1) / b;
        }

        private static void ReleaseBuffer(ComputeBuffer buffer)
        {
            try
            {
                buffer?.Release();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning(
                    $"[Texture Compressor] Failed to release ComputeBuffer: {e.Message}"
                );
            }
        }
    }
}
