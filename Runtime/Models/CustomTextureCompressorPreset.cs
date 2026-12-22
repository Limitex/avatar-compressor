using UnityEngine;

namespace dev.limitex.avatar.compressor
{
    [CreateAssetMenu(
        fileName = "NewTextureCompressorPreset",
        menuName = "Avatar Compressor/Texture Compressor/CustomTextureCompressorPreset"
    )]
    internal sealed class CustomTextureCompressorPreset : ScriptableObject
    {
        public bool Lock = false;

        [TextArea(2, 4)]
        public string Description = "";

        public string MenuPath = "";

        public int MenuOrder = 1000;

        public AnalysisStrategyType Strategy = AnalysisStrategyType.Combined;

        [Range(0f, 1f)]
        public float FastWeight = 0.3f;

        [Range(0f, 1f)]
        public float HighAccuracyWeight = 0.5f;

        [Range(0f, 1f)]
        public float PerceptualWeight = 0.2f;

        [Range(0f, 1f)]
        public float HighComplexityThreshold = 0.7f;

        [Range(0f, 1f)]
        public float LowComplexityThreshold = 0.2f;

        [Range(1, 4)]
        public int MinDivisor = 1;

        [Range(2, 16)]
        public int MaxDivisor = 8;

        public int MaxResolution = 2048;

        public int MinResolution = 64;

        public bool ForcePowerOfTwo = true;

        public int MinSourceSize = 256;

        public int SkipIfSmallerThan = 128;

        public CompressionPlatform TargetPlatform = CompressionPlatform.Auto;

        public bool UseHighQualityFormatForHighComplexity = true;

        public void ApplyTo(TextureCompressor compressor)
        {
            compressor.Strategy = Strategy;
            compressor.FastWeight = FastWeight;
            compressor.HighAccuracyWeight = HighAccuracyWeight;
            compressor.PerceptualWeight = PerceptualWeight;
            compressor.HighComplexityThreshold = HighComplexityThreshold;
            compressor.LowComplexityThreshold = LowComplexityThreshold;
            compressor.MinDivisor = MinDivisor;
            compressor.MaxDivisor = MaxDivisor;
            compressor.MaxResolution = MaxResolution;
            compressor.MinResolution = MinResolution;
            compressor.ForcePowerOfTwo = ForcePowerOfTwo;
            compressor.MinSourceSize = MinSourceSize;
            compressor.SkipIfSmallerThan = SkipIfSmallerThan;
            compressor.TargetPlatform = TargetPlatform;
            compressor.UseHighQualityFormatForHighComplexity =
                UseHighQualityFormatForHighComplexity;
        }

        public void CopyFrom(TextureCompressor compressor)
        {
            Strategy = compressor.Strategy;
            FastWeight = compressor.FastWeight;
            HighAccuracyWeight = compressor.HighAccuracyWeight;
            PerceptualWeight = compressor.PerceptualWeight;
            HighComplexityThreshold = compressor.HighComplexityThreshold;
            LowComplexityThreshold = compressor.LowComplexityThreshold;
            MinDivisor = compressor.MinDivisor;
            MaxDivisor = compressor.MaxDivisor;
            MaxResolution = compressor.MaxResolution;
            MinResolution = compressor.MinResolution;
            ForcePowerOfTwo = compressor.ForcePowerOfTwo;
            MinSourceSize = compressor.MinSourceSize;
            SkipIfSmallerThan = compressor.SkipIfSmallerThan;
            TargetPlatform = compressor.TargetPlatform;
            UseHighQualityFormatForHighComplexity =
                compressor.UseHighQualityFormatForHighComplexity;
        }

        public bool MatchesSettings(TextureCompressor compressor)
        {
            return Strategy == compressor.Strategy
                && Mathf.Approximately(FastWeight, compressor.FastWeight)
                && Mathf.Approximately(HighAccuracyWeight, compressor.HighAccuracyWeight)
                && Mathf.Approximately(PerceptualWeight, compressor.PerceptualWeight)
                && Mathf.Approximately(HighComplexityThreshold, compressor.HighComplexityThreshold)
                && Mathf.Approximately(LowComplexityThreshold, compressor.LowComplexityThreshold)
                && MinDivisor == compressor.MinDivisor
                && MaxDivisor == compressor.MaxDivisor
                && MaxResolution == compressor.MaxResolution
                && MinResolution == compressor.MinResolution
                && ForcePowerOfTwo == compressor.ForcePowerOfTwo
                && MinSourceSize == compressor.MinSourceSize
                && SkipIfSmallerThan == compressor.SkipIfSmallerThan
                && TargetPlatform == compressor.TargetPlatform
                && UseHighQualityFormatForHighComplexity
                    == compressor.UseHighQualityFormatForHighComplexity;
        }

        /// <param name="fieldName">
        /// A TextureCompressor field name. Names that are not preset fields return false.
        /// </param>
        public bool IsFieldModified(string fieldName, TextureCompressor compressor)
        {
            return fieldName switch
            {
                nameof(Strategy) => Strategy != compressor.Strategy,
                nameof(FastWeight) => !Mathf.Approximately(FastWeight, compressor.FastWeight),
                nameof(HighAccuracyWeight) => !Mathf.Approximately(
                    HighAccuracyWeight,
                    compressor.HighAccuracyWeight
                ),
                nameof(PerceptualWeight) => !Mathf.Approximately(
                    PerceptualWeight,
                    compressor.PerceptualWeight
                ),
                nameof(HighComplexityThreshold) => !Mathf.Approximately(
                    HighComplexityThreshold,
                    compressor.HighComplexityThreshold
                ),
                nameof(LowComplexityThreshold) => !Mathf.Approximately(
                    LowComplexityThreshold,
                    compressor.LowComplexityThreshold
                ),
                nameof(MinDivisor) => MinDivisor != compressor.MinDivisor,
                nameof(MaxDivisor) => MaxDivisor != compressor.MaxDivisor,
                nameof(MaxResolution) => MaxResolution != compressor.MaxResolution,
                nameof(MinResolution) => MinResolution != compressor.MinResolution,
                nameof(ForcePowerOfTwo) => ForcePowerOfTwo != compressor.ForcePowerOfTwo,
                nameof(MinSourceSize) => MinSourceSize != compressor.MinSourceSize,
                nameof(SkipIfSmallerThan) => SkipIfSmallerThan != compressor.SkipIfSmallerThan,
                nameof(TargetPlatform) => TargetPlatform != compressor.TargetPlatform,
                nameof(UseHighQualityFormatForHighComplexity) =>
                    UseHighQualityFormatForHighComplexity
                        != compressor.UseHighQualityFormatForHighComplexity,
                _ => false,
            };
        }
    }
}
