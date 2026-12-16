using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal sealed class TextureFormatSelector
    {
        private readonly CompressionPlatform _targetPlatform;
        private readonly bool _useHighQualityFormatForHighComplexity;
        private readonly float _highQualityComplexityThreshold;

        public TextureFormatSelector(
            CompressionPlatform targetPlatform = CompressionPlatform.Auto,
            bool useHighQualityFormatForHighComplexity = true,
            float highQualityComplexityThreshold = 0.7f
        )
        {
            _targetPlatform = targetPlatform;
            _useHighQualityFormatForHighComplexity = useHighQualityFormatForHighComplexity;
            _highQualityComplexityThreshold = highQualityComplexityThreshold;
        }

        /// <summary>
        /// Picks a format from the platform, whether the texture is a normal map, its complexity
        /// and its alpha. Frozen overrides and the source format are handled by
        /// <see cref="ResolveTargetFormat"/>.
        /// </summary>
        public TextureFormat PredictFormat(bool isNormalMap, float complexity, bool hasAlpha)
        {
            var platform = ResolvePlatform(_targetPlatform);

            if (platform == CompressionPlatform.Mobile)
            {
                return SelectMobileFormat(isNormalMap, complexity, hasAlpha);
            }
            else
            {
                return SelectDesktopFormat(isNormalMap, complexity, hasAlpha);
            }
        }

        /// <summary>
        /// A frozen format override comes first. Otherwise a source that is already compressed
        /// keeps its format, and any other texture gets the format from
        /// <see cref="PredictFormat"/>.
        /// </summary>
        public TextureFormat ResolveTargetFormat(
            TextureFormat sourceFormat,
            bool isNormalMap,
            float complexity,
            bool hasAlpha,
            FrozenTextureFormat? frozenFormat
        )
        {
            if (frozenFormat.HasValue && frozenFormat.Value != FrozenTextureFormat.Auto)
                return ConvertFrozenFormat(frozenFormat.Value);
            if (TextureFormatInfo.IsCompressed(sourceFormat))
                return sourceFormat;
            return PredictFormat(isNormalMap, complexity, hasAlpha);
        }

        public static TextureFormat ConvertFrozenFormat(FrozenTextureFormat format)
        {
            return format switch
            {
                FrozenTextureFormat.DXT1 => TextureFormat.DXT1,
                FrozenTextureFormat.DXT5 => TextureFormat.DXT5,
                FrozenTextureFormat.BC5 => TextureFormat.BC5,
                FrozenTextureFormat.BC7 => TextureFormat.BC7,
                FrozenTextureFormat.ASTC_4x4 => TextureFormat.ASTC_4x4,
                FrozenTextureFormat.ASTC_6x6 => TextureFormat.ASTC_6x6,
                FrozenTextureFormat.ASTC_8x8 => TextureFormat.ASTC_8x8,
                _ => throw new System.ArgumentException($"Unsupported frozen format: {format}"),
            };
        }

        /// <summary>
        /// Auto picks Mobile when the active build target is Android or iOS, and Desktop
        /// otherwise.
        /// </summary>
        public static CompressionPlatform ResolvePlatform(CompressionPlatform setting)
        {
            if (setting != CompressionPlatform.Auto)
            {
                return setting;
            }

            var target = EditorUserBuildSettings.activeBuildTarget;
            return (target == BuildTarget.Android || target == BuildTarget.iOS)
                ? CompressionPlatform.Mobile
                : CompressionPlatform.Desktop;
        }

        private TextureFormat SelectDesktopFormat(bool isNormalMap, float complexity, bool hasAlpha)
        {
            if (isNormalMap)
            {
                // BC5 has no alpha channel, so a normal map with alpha needs BC7.
                if (hasAlpha)
                {
                    return TextureFormat.BC7;
                }
                // BC5 spends all its bits on the two channels a normal map needs.
                return TextureFormat.BC5;
            }
            else if (
                _useHighQualityFormatForHighComplexity
                && complexity >= _highQualityComplexityThreshold
            )
            {
                return TextureFormat.BC7;
            }
            else if (hasAlpha)
            {
                return TextureFormat.DXT5;
            }
            else
            {
                return TextureFormat.DXT1;
            }
        }

        private TextureFormat SelectMobileFormat(bool isNormalMap, float complexity, bool hasAlpha)
        {
            if (isNormalMap)
            {
                return TextureFormat.ASTC_4x4;
            }

            // A texture with alpha never gets ASTC 8x8. Its lowest format is ASTC 6x6, which
            // preserves its transparency edges.
            if (hasAlpha)
            {
                if (
                    _useHighQualityFormatForHighComplexity
                    && complexity >= _highQualityComplexityThreshold
                )
                {
                    return TextureFormat.ASTC_4x4;
                }
                else
                {
                    return TextureFormat.ASTC_6x6;
                }
            }

            if (
                _useHighQualityFormatForHighComplexity
                && complexity >= _highQualityComplexityThreshold
            )
            {
                return TextureFormat.ASTC_4x4;
            }
            else if (
                complexity
                >= _highQualityComplexityThreshold * AnalysisConstants.MediumComplexityRatio
            )
            {
                return TextureFormat.ASTC_6x6;
            }
            else
            {
                return TextureFormat.ASTC_8x8;
            }
        }

        /// <summary>
        /// Returns true if any sampled pixel has alpha below
        /// <see cref="AnalysisConstants.SignificantAlphaThreshold"/>. Large textures are sampled
        /// with a stride so the check stays fast.
        /// </summary>
        public static bool HasSignificantAlpha(Texture2D texture)
        {
            // Assume alpha exists for null or non-readable textures to preserve quality.
            if (texture == null || !texture.isReadable)
                return true;

            try
            {
                var pixels = texture.GetPixels32();
                int sampleCount = Mathf.Min(pixels.Length, AnalysisConstants.MaxAlphaSampleCount);
                int step = Mathf.Max(1, pixels.Length / sampleCount);

                for (int i = 0; i < pixels.Length; i += step)
                {
                    if (pixels[i].a < AnalysisConstants.SignificantAlphaThreshold)
                    {
                        return true;
                    }
                }
                return false;
            }
            catch (System.Exception e)
            {
                // Assume alpha exists on error to preserve quality
                Debug.LogWarning(
                    $"[TextureCompressor] Alpha detection failed, assuming alpha exists: {e.Message}"
                );
                return true;
            }
        }
    }
}
