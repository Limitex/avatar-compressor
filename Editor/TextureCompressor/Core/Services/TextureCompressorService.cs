using System;
using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal sealed class TextureCompressorService : ICompressor
    {
        public string Name => "Texture Compressor";

        private readonly TextureCompressor _config;
        private readonly TextureCollector _collector;
        private readonly TextureProcessor _processor;
        private readonly TextureFormatSelector _formatSelector;
        private readonly ComplexityCalculator _complexityCalc;
        private readonly TextureAnalyzer _analyzer;
        private readonly NormalMapPreprocessor _normalMapPreprocessor;
        private readonly Dictionary<string, FrozenTextureSettings> _frozenLookup;

        private readonly AnimationUsageMap _animationUsageMap;
        private readonly IUnusedSlotOptimizer _unusedSlotOptimizer;
        private readonly bool _unusedDetectionEnabled;
        private readonly ILilToonBaker _lilToonBaker;
        private readonly bool _lilToonBakeEnabled;

        // These flags limit each warning to one per build, because each build creates its own
        // service.
        private bool _streamingMipmapsWarningShown;

        private bool _buildContextWarningShown;

        // The backend preferences have no default values. Production code reads them from
        // TextureCompressorPreferences, and tests have to choose a backend explicitly so their
        // results are deterministic.
        public TextureCompressorService(
            TextureCompressor config,
            AnalysisBackendPreference backendPreference,
            ResizeBackendPreference resizeBackendPreference,
            AnimationUsageMap animationUsageMap = null,
            IUnusedSlotOptimizer unusedSlotOptimizer = null,
            ILilToonBaker lilToonBaker = null
        )
        {
            _config = config;

            _frozenLookup = FrozenTextureSettings.BuildLookup(config.FrozenTextures);

            _animationUsageMap = animationUsageMap;
            _unusedSlotOptimizer = unusedSlotOptimizer;
            _unusedDetectionEnabled =
                config.DetectUnusedTextures
                && animationUsageMap != null
                && unusedSlotOptimizer != null
                && unusedSlotOptimizer.IsAvailable;

            _lilToonBaker = lilToonBaker;
            _lilToonBakeEnabled =
                config.BakeLilToonTextures
                && animationUsageMap != null
                && lilToonBaker != null
                && lilToonBaker.IsAvailable;

            _collector = new TextureCollector(
                config.MinSourceSize,
                config.SkipIfSmallerThan,
                config.ProcessMainTextures,
                config.ProcessNormalMaps,
                config.ProcessEmissionMaps,
                config.ProcessOtherTextures,
                config.SkipUnknownUncompressedTextures,
                config.ExcludedPaths,
                config.ExcludedTextures,
                config.FrozenTextures
            );

            _processor = new TextureProcessor(
                config.MinResolution,
                config.MaxResolution,
                config.ForcePowerOfTwo,
                resizeBackendPreference
            );

            _formatSelector = new TextureFormatSelector(
                config.TargetPlatform,
                config.UseHighQualityFormatForHighComplexity,
                config.HighComplexityThreshold
            );

            _complexityCalc = new ComplexityCalculator(
                config.HighComplexityThreshold,
                config.LowComplexityThreshold,
                config.MinDivisor,
                config.MaxDivisor
            );

            _analyzer = new TextureAnalyzer(
                config.Strategy,
                config.FastWeight,
                config.HighAccuracyWeight,
                config.PerceptualWeight,
                _processor,
                backendPreference
            );

            _normalMapPreprocessor = new NormalMapPreprocessor();
        }

        /// <summary>
        /// Compresses the textures of materials on Renderers in the hierarchy. Materials that only
        /// animations or other components reference are not processed.
        /// </summary>
        /// <remarks>
        /// The Renderers under <paramref name="root"/> get cloned materials in place of their
        /// current ones. The material assets (.mat) themselves stay unchanged, but outside an NDMF
        /// build the change lands on the Renderers in the open scene. Builds should go through the
        /// NDMF plugin (TextureCompressorPass), which works on a copy of the avatar and also
        /// handles materials that animations reference.
        /// </remarks>
        public void Compress(GameObject root, bool enableLogging)
        {
            WarnIfNotInBuildContext(root);

            var references = MaterialCollector.CollectFromRenderers(root);
            CompressWithMappings(references, enableLogging);
        }

        /// <summary>
        /// Warns once when a Renderer still uses a material asset file, which suggests the service
        /// runs outside an NDMF build.
        /// </summary>
        private void WarnIfNotInBuildContext(GameObject root)
        {
            if (_buildContextWarningShown)
                return;

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in renderers)
            {
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null)
                        continue;

                    string assetPath = AssetDatabase.GetAssetPath(material);
                    if (!string.IsNullOrEmpty(assetPath))
                    {
                        _buildContextWarningShown = true;
                        Debug.LogWarning(
                            $"[{Name}] Material '{material.name}' is an asset file ({assetPath}). "
                                + "This suggests usage outside an NDMF build. "
                                + "The asset files themselves are not modified, "
                                + "but the Renderer's material references will be changed. "
                                + "Use the NDMF plugin for a non-destructive workflow."
                        );
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// Clones the referenced materials and compresses their textures.
        /// </summary>
        /// <returns>
        /// Both dictionaries map an original texture or material to its replacement.
        /// </returns>
        public (
            Dictionary<Texture2D, Texture2D> ProcessedTextures,
            Dictionary<Material, Material> ClonedMaterials
        ) CompressWithMappings(
            IEnumerable<MaterialReference> materialReferences,
            bool enableLogging
        )
        {
            var referenceList = materialReferences.ToList();

            var clonedMaterials = MaterialCloner.CloneAndReplace(referenceList);

            var clonedMaterialList = clonedMaterials.Values.ToList();

            // Baking runs before pruning and collection so the baked texture is what gets
            // analyzed and compressed. The baker clears the input slots it consumes, such as
            // gradation maps, the 2nd and 3rd layers and alpha masks. The pruning below only
            // removes leftovers on layers the bake turned off, for example a dissolve mask that
            // is still assigned.
            if (_lilToonBakeEnabled)
            {
                BakeLilToonAdjustments(clonedMaterialList, enableLogging);
            }

            // Pruning has to run before texture collection. The UnusedSlotPruner remarks explain
            // why.
            if (_unusedDetectionEnabled)
            {
                PruneUnusedSlots(clonedMaterialList, enableLogging);
            }

            var textures = new Dictionary<Texture2D, TextureInfo>();
            _collector.CollectFromMaterials(clonedMaterialList, textures);

            if (textures.Count == 0)
            {
                if (enableLogging)
                {
                    Debug.Log($"[{Name}] No textures found to process.");
                }
                return (new Dictionary<Texture2D, Texture2D>(), clonedMaterials);
            }

            if (enableLogging)
            {
                Debug.Log($"[{Name}] Processing {textures.Count} textures...");
            }

            var rawScores = _analyzer.AnalyzeBatch(textures);

            // Loop over the inputs because the backend may return fewer keys than it was given.
            var analysisResults = new Dictionary<Texture2D, TextureAnalysisResult>();
            foreach (var kvp in textures)
            {
                var texture = kvp.Key;
                var info = kvp.Value;
                if (!rawScores.TryGetValue(texture, out var score))
                    continue;

                analysisResults[texture] = AnalysisResultHelper.BuildResult(
                    score,
                    texture.width,
                    texture.height,
                    info.IsEmission,
                    info.IsNormalMap,
                    _complexityCalc,
                    _processor
                );
            }

            // Each texture goes through resize, preprocessing, compression and registration before
            // the next one starts. That keeps only one intermediate texture alive at a time.
            var processedTextures = new Dictionary<Texture2D, Texture2D>();

            foreach (var kvp in textures)
            {
                var originalTexture = kvp.Key;
                var textureInfo = kvp.Value;

                var resolved = ResolveAnalysis(
                    originalTexture,
                    textureInfo,
                    analysisResults,
                    enableLogging
                );
                if (resolved == null)
                    continue;

                var analysis = resolved.Value.Analysis;
                var formatOverride = resolved.Value.FormatOverride;
                var sourceFormat = originalTexture.format;
                bool isNormalMap = textureInfo.IsNormalMap;

                var resizedTexture = _processor.ResizeSingle(
                    originalTexture,
                    analysis,
                    isNormalMap
                );
                if (resizedTexture == null)
                    continue;

                // Alpha is checked on the resized texture because that is the data being
                // compressed. Small transparent areas can disappear when the texture is scaled
                // down, and the texture can then use a smaller opaque format.
                bool hasAlpha = TextureFormatSelector.HasSignificantAlpha(resizedTexture);

                var targetFormat = _formatSelector.ResolveTargetFormat(
                    sourceFormat,
                    isNormalMap,
                    analysis.NormalizedComplexity,
                    hasAlpha,
                    formatOverride
                );

                var sourceLayout = isNormalMap
                    ? NormalMapSourceLayoutDetector.Resolve(originalTexture, sourceFormat)
                    : NormalMapPreprocessor.SourceLayout.Auto;

                bool preserveAlpha =
                    isNormalMap
                    && NormalMapPreprocessor.ShouldPreserveSemanticAlpha(
                        targetFormat,
                        sourceLayout,
                        hasAlpha
                    );

                // Normal map preprocessing overwrites the pixels. The copy taken here is restored
                // before the fallback compression runs.
                Color32[] originalPixels = null;
                // The resizer always returns a readable texture. This check is only a safeguard.
                if (isNormalMap && resizedTexture.isReadable)
                {
                    originalPixels = resizedTexture.GetPixels32();
                }

                // TryPreprocessAndCompress catches failures in both steps. A failed preprocessing
                // step also leads to the pixel restore and the fallback.
                if (resizedTexture.format != targetFormat)
                {
                    if (
                        !TryPreprocessAndCompress(
                            resizedTexture,
                            sourceFormat,
                            targetFormat,
                            isNormalMap,
                            preserveAlpha,
                            sourceLayout
                        )
                    )
                    {
                        if (originalPixels != null)
                        {
                            resizedTexture.SetPixels32(originalPixels);
                            resizedTexture.Apply(resizedTexture.mipmapCount > 1);
                        }

                        if (
                            !ApplyFallbackCompression(
                                resizedTexture,
                                sourceFormat,
                                isNormalMap,
                                sourceLayout
                            )
                        )
                        {
                            UnityEngine.Object.DestroyImmediate(resizedTexture);
                            continue;
                        }
                    }
                }

                resizedTexture.name = originalTexture.name + "_compressed";

                if (enableLogging)
                {
                    var frozenInfo =
                        formatOverride.HasValue && formatOverride.Value != FrozenTextureFormat.Auto
                            ? " [frozen]"
                            : "";
                    Debug.Log(
                        $"[{Name}] {originalTexture.name}: "
                            + $"{originalTexture.width}x{originalTexture.height} -> "
                            + $"{resizedTexture.width}x{resizedTexture.height} ({resizedTexture.format}){frozenInfo} "
                            + $"(Complexity: {analysis.NormalizedComplexity:P0}, "
                            + $"Divisor: {analysis.RecommendedDivisor}x)"
                    );
                }

                // Enable mipmap streaming to avoid NDMF warnings
                using var serializedTexture = new SerializedObject(resizedTexture);
                var streamingMipmaps = serializedTexture.FindProperty("m_StreamingMipmaps");
                if (streamingMipmaps != null)
                {
                    streamingMipmaps.boolValue = true;
                    serializedTexture.ApplyModifiedPropertiesWithoutUndo();
                }
                else if (!_streamingMipmapsWarningShown)
                {
                    _streamingMipmapsWarningShown = true;
                    Debug.LogWarning(
                        $"[{Name}] Could not enable streaming mipmaps because the property "
                            + "'m_StreamingMipmaps' was not found. "
                            + "This Unity version may store the setting differently."
                    );
                }

                ObjectRegistry.RegisterReplacedObject(originalTexture, resizedTexture);

                foreach (var reference in textureInfo.References)
                {
                    reference.Material.SetTexture(reference.PropertyName, resizedTexture);
                }

                processedTextures[originalTexture] = resizedTexture;
            }

            if (enableLogging)
            {
                LogSummary(textures, processedTextures);
            }

            return (processedTextures, clonedMaterials);
        }

        /// <summary>
        /// Runs the baker on every cloned material. The baker decides per material whether it is
        /// lilToon, whether there is anything to bake and whether an input is animated. It also
        /// receives the collector's filter, which keeps excluded and frozen-skipped textures from
        /// being baked, and <see cref="IsProtectedTexture"/>, which keeps protected textures from
        /// being repainted or consumed.
        /// </summary>
        private void BakeLilToonAdjustments(List<Material> clonedMaterials, bool enableLogging)
        {
            int bakedSlots = 0;
            int skippedByAnimation = 0;

            foreach (var material in clonedMaterials)
            {
                try
                {
                    var result = _lilToonBaker.Bake(
                        material,
                        _animationUsageMap.AnimatedProperties,
                        _collector.WouldProcess,
                        IsProtectedTexture
                    );
                    bakedSlots += result.BakedSlots;
                    skippedByAnimation += result.SkippedByAnimation;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning(
                        $"[{Name}] lilToon texture baking failed for material "
                            + $"'{material.name}': {ex.Message}. The material keeps its "
                            + "unbaked adjustments and the build continues."
                    );
                }
            }

            if (enableLogging && (bakedSlots > 0 || skippedByAnimation > 0))
            {
                Debug.Log(
                    $"[{Name}] lilToon texture baking: baked {bakedSlots} texture slot(s), "
                        + $"skipped {skippedByAnimation} bake(s) whose inputs are driven by "
                        + "animation."
                );
            }
        }

        /// <summary>
        /// Runs <see cref="UnusedSlotPruner"/> over the cloned materials with frozen textures
        /// protected, and logs what was removed.
        /// </summary>
        private void PruneUnusedSlots(List<Material> clonedMaterials, bool enableLogging)
        {
            var result = UnusedSlotPruner.Prune(
                _unusedSlotOptimizer,
                _animationUsageMap,
                clonedMaterials,
                IsFrozenTexture
            );

            if (enableLogging && (result.ClearedSlots > 0 || result.DroppedTextures > 0))
            {
                Debug.Log(
                    $"[{Name}] Unused-slot detection: cleared {result.ClearedSlots} unused texture "
                        + $"slot(s), dropped {result.DroppedTextures} now-unreferenced texture(s) "
                        + "from the build."
                );
            }
        }

        /// <summary>
        /// Returns true for textures the lilToon bake must not repaint or drop. Frozen textures are
        /// included because the user wants them shipped as configured. A texture referenced by an
        /// animation curve ships with the avatar anyway, and consuming its slot would only stop it
        /// from being collected and compressed. <see cref="UnusedSlotPruner"/> restores slots for
        /// the same reason.
        /// </summary>
        private bool IsProtectedTexture(Texture2D texture)
        {
            return IsFrozenTexture(texture) || _animationUsageMap.IsTextureAnimated(texture);
        }

        /// <summary>
        /// Unused-slot detection must never remove a frozen texture from the avatar, because the
        /// user froze it to ship it as configured.
        /// </summary>
        private bool IsFrozenTexture(Texture2D texture)
        {
            if (_frozenLookup.Count == 0 || texture == null)
                return false;

            string assetPath = AssetDatabase.GetAssetPath(
                TextureCollector.ResolveOriginalObject(texture)
            );
            if (string.IsNullOrEmpty(assetPath))
                return false;

            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            return !string.IsNullOrEmpty(guid) && _frozenLookup.ContainsKey(guid);
        }

        /// <summary>
        /// Uses the frozen settings when the texture is frozen and the analysis result otherwise.
        /// </summary>
        /// <returns>Null if the texture should be skipped.</returns>
        private (
            TextureAnalysisResult Analysis,
            FrozenTextureFormat? FormatOverride
        )? ResolveAnalysis(
            Texture2D originalTexture,
            TextureInfo textureInfo,
            Dictionary<Texture2D, TextureAnalysisResult> analysisResults,
            bool enableLogging
        )
        {
            string guid = textureInfo.AssetGuid;

            // The collector keeps frozen textures that are not set to Skip, and their frozen
            // settings apply here.
            if (
                !string.IsNullOrEmpty(guid)
                && _frozenLookup.TryGetValue(guid, out var frozenSettings)
                && !frozenSettings.Skip
            )
            {
                int divisor = frozenSettings.Divisor;
                Vector2Int resolution = _processor.CalculateNewDimensions(
                    originalTexture.width,
                    originalTexture.height,
                    divisor
                );

                // Auto format must match the unfrozen result. The default only covers a missing
                // analysis.
                float complexity = analysisResults.TryGetValue(originalTexture, out var analyzed)
                    ? analyzed.NormalizedComplexity
                    : AnalysisConstants.DefaultComplexityScore;

                // Alpha is detected later on the resized texture, which is always readable.
                var analysis = new TextureAnalysisResult(complexity, divisor, resolution);

                if (enableLogging)
                {
                    Debug.Log(
                        $"[{Name}] Using frozen settings for '{originalTexture.name}': "
                            + $"Divisor={divisor}, Format={frozenSettings.Format}"
                    );
                }

                return (analysis, frozenSettings.Format);
            }

            if (!analysisResults.TryGetValue(originalTexture, out var analysisResult))
            {
                Debug.LogWarning(
                    $"[{Name}] Skipping texture '{originalTexture.name}': analysis failed"
                );
                return null;
            }

            return (analysisResult, null);
        }

        /// <summary>
        /// Preprocesses a normal map and then compresses the texture. A failure in either step
        /// returns false so the caller can fall back.
        /// </summary>
        private bool TryPreprocessAndCompress(
            Texture2D texture,
            TextureFormat sourceFormat,
            TextureFormat targetFormat,
            bool isNormalMap,
            bool preserveAlpha,
            NormalMapPreprocessor.SourceLayout sourceLayout
        )
        {
            try
            {
                if (isNormalMap)
                {
                    _normalMapPreprocessor.PrepareForCompression(
                        texture,
                        sourceFormat,
                        targetFormat,
                        preserveAlpha,
                        sourceLayout
                    );
                }

                EditorUtility.CompressTexture(
                    texture,
                    targetFormat,
                    TextureCompressionQuality.Best
                );
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning(
                    $"[{Name}] Failed to compress texture to {targetFormat}: {e.Message}. "
                        + "Attempting fallback."
                );
                return false;
            }
        }

        private bool ApplyFallbackCompression(
            Texture2D texture,
            TextureFormat sourceFormat,
            bool isNormalMap,
            NormalMapPreprocessor.SourceLayout sourceLayout
        )
        {
            try
            {
                var platform = TextureFormatSelector.ResolvePlatform(_config.TargetPlatform);
                var fallbackFormat =
                    platform == CompressionPlatform.Mobile
                        ? TextureFormat.ASTC_6x6
                        : TextureFormat.DXT5;

                if (isNormalMap)
                {
                    // The fallback is DXT5 or ASTC, and only BC7 can keep alpha in a normal map.
                    _normalMapPreprocessor.PrepareForCompression(
                        texture,
                        sourceFormat,
                        fallbackFormat,
                        preserveAlpha: false,
                        sourceLayout
                    );
                }

                EditorUtility.CompressTexture(
                    texture,
                    fallbackFormat,
                    TextureCompressionQuality.Normal
                );
                Debug.Log($"[{Name}] Fallback compression to {fallbackFormat} succeeded.");
                return true;
            }
            catch (System.Exception fallbackEx)
            {
                Debug.LogError(
                    $"[{Name}] Fallback compression also failed: {fallbackEx.Message}. "
                        + "Texture will remain uncompressed."
                );
                return false;
            }
        }

        private void LogSummary(
            Dictionary<Texture2D, TextureInfo> original,
            Dictionary<Texture2D, Texture2D> processed
        )
        {
            long originalSize = 0;
            long compressedSize = 0;

            foreach (var kvp in original)
            {
                var origTex = kvp.Key;
                originalSize += Profiler.GetRuntimeMemorySizeLong(origTex);

                if (processed.TryGetValue(origTex, out var compTex))
                {
                    compressedSize += Profiler.GetRuntimeMemorySizeLong(compTex);
                }
            }

            float savings = originalSize > 0 ? 1f - (float)compressedSize / originalSize : 0f;

            Debug.Log(
                $"[{Name}] Complete: "
                    + $"{originalSize / 1024f / 1024f:F2}MB -> {compressedSize / 1024f / 1024f:F2}MB "
                    + $"({savings:P0} reduction)"
            );
        }
    }
}
