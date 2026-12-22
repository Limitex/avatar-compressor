namespace dev.limitex.avatar.compressor.editor.texture
{
    internal static class AnalysisConstants
    {
        #region Image Processing

        /// <summary>
        /// The DCT works on blocks of the same size as JPEG.
        /// </summary>
        public const int DctBlockSize = 8;

        /// <summary>
        /// A coefficient whose index sum u + v is at most this value counts as low frequency.
        /// That covers the DC term and the lowest AC terms.
        /// Must match DCT_HIGH_FREQ_THRESHOLD in TextureAnalysisCommon.hlsl.
        /// </summary>
        public const int DctHighFrequencyThreshold = 2;

        /// <summary>
        /// Gray values are quantized to this many levels before the co-occurrence matrix is
        /// built. A small number keeps the matrix cheap to fill at some cost in accuracy.
        /// </summary>
        public const int GlcmLevels = 16;

        /// <summary>
        /// There is one bin for each 8-bit gray level.
        /// </summary>
        public const int HistogramBins = 256;

        #endregion

        #region Sampling

        /// <summary>
        /// Textures with more pixels than this are downsampled before analysis. That keeps the
        /// cost of a large texture bounded.
        /// </summary>
        public const int MaxSampledPixels = 262144;

        public const int MinSampledDimension = 64;

        /// <summary>
        /// The Sobel gradient and spatial frequency passes sample every step-th pixel along each
        /// axis, where step = max(1, width / SobelSamplingDenominator).
        /// Must match SOBEL_SAMPLING_DENOMINATOR in TextureAnalysisCommon.hlsl.
        /// </summary>
        public const int SobelSamplingDenominator = 256;

        /// <summary>
        /// The edge density pass samples every step-th pixel along each axis, where
        /// step = max(1, width / EdgeDensitySamplingDenominator).
        /// Must match EDGE_DENSITY_SAMPLING_DENOMINATOR in TextureAnalysisCommon.hlsl.
        /// </summary>
        public const int EdgeDensitySamplingDenominator = 128;

        /// <summary>
        /// The DCT pass analyzes every blockStep-th block, where
        /// blockStep = max(1, blocksX / DctBlockSamplingDenominator).
        /// </summary>
        public const int DctBlockSamplingDenominator = 16;

        #endregion

        #region Analysis Thresholds

        /// <summary>
        /// Pixels with alpha below this value count as transparent.
        /// Must match ALPHA_THRESHOLD in TextureAnalysisCommon.hlsl.
        /// </summary>
        public const float AlphaThreshold = 0.1f;

        /// <summary>
        /// The perceptual strategy returns <see cref="DefaultComplexityScore"/> for textures
        /// smaller than this in either dimension.
        /// </summary>
        public const int MinAnalysisDimension = 8;

        /// <summary>
        /// A texture with fewer opaque pixels than this is too sparse to analyze and gets a
        /// reduced score instead. See <see cref="SparseTexturePenalty"/>.
        /// </summary>
        public const int MinOpaquePixelsForStandardAnalysis = 100;

        public const int MinNormalMapDimension = 4;

        /// <summary>
        /// When the combined strategy's weights add up to less than this, it averages the three
        /// scores with equal weight.
        /// </summary>
        public const float ZeroWeightThreshold = 0.0001f;

        /// <summary>
        /// The CPU and GPU analysis both use this value to avoid dividing by zero.
        /// Must match EPSILON in TextureAnalysisCommon.hlsl.
        /// </summary>
        public const float Epsilon = 0.0001f;

        #endregion

        #region Fast Strategy Weights

        public const float FastGradientWeight = 0.4f;
        public const float FastSpatialFrequencyWeight = 0.35f;
        public const float FastColorVarianceWeight = 0.25f;

        #endregion

        #region Fast Strategy Normalization Bounds

        public const float GradientPercentileLow = 0.059f;
        public const float GradientPercentileHigh = 0.944f;
        public const float SpatialFreqPercentileLow = 0.012f;
        public const float SpatialFreqPercentileHigh = 0.177f;
        public const float ColorVariancePercentileLow = 0.006f;
        public const float ColorVariancePercentileHigh = 0.094f;

        #endregion

        #region High Accuracy Strategy Weights

        public const float HighAccuracyDctWeight = 0.35f;
        public const float HighAccuracyContrastWeight = 0.25f;
        public const float HighAccuracyHomogeneityWeight = 0.20f;
        public const float HighAccuracyEnergyWeight = 0.10f;
        public const float HighAccuracyEntropyWeight = 0.10f;

        #endregion

        #region High Accuracy Strategy Normalization Bounds

        public const float EntropyPercentileLow = 2.06f;
        public const float EntropyPercentileHigh = 7.21f;
        public const float ContrastPercentileLow = 5.15f;
        public const float ContrastPercentileHigh = 82.4f;

        #endregion

        #region Perceptual Strategy Weights

        public const float PerceptualVarianceWeight = 0.4f;
        public const float PerceptualEdgeWeight = 0.3f;
        public const float PerceptualDetailWeight = 0.3f;

        public const int PerceptualBlockSize = 4;

        /// <summary>
        /// Must match DETAIL_DENSITY_BLOCK_SIZE in TextureAnalysisCommon.hlsl.
        /// </summary>
        public const int DetailDensityBlockSize = 16;

        /// <summary>
        /// A block with variance at or below this value never counts as detailed.
        /// Must match DETAIL_DENSITY_MIN_THRESHOLD in TextureAnalysisCommon.hlsl.
        /// </summary>
        public const float DetailDensityMinThreshold = 0.005f;

        /// <summary>
        /// A block counts as detailed when its variance is above the average block variance
        /// times this value. <see cref="DetailDensityMinThreshold"/> sets the lower bound.
        /// Must match DETAIL_DENSITY_VARIANCE_MULTIPLIER in TextureAnalysisCommon.hlsl.
        /// </summary>
        public const float DetailDensityVarianceMultiplier = 0.5f;

        #endregion

        #region Perceptual Strategy Normalization Bounds

        public const float VariancePercentileLow = 0.00105f;
        public const float VariancePercentileHigh = 0.0525f;
        public const float EdgePercentileLow = 0.021f;
        public const float EdgePercentileHigh = 0.315f;

        #endregion

        #region Normal Map Analysis

        /// <summary>
        /// Multiplying the average normal variation by this value before the clamp spreads typical
        /// normal maps over more of the score range.
        /// </summary>
        public const float NormalMapVariationMultiplier = 2f;

        public const int NormalMapSampleStep = 2;

        #endregion

        #region Combined Strategy Defaults

        public const float CombinedDefaultFastWeight = 0.3f;
        public const float CombinedDefaultHighAccuracyWeight = 0.5f;
        public const float CombinedDefaultPerceptualWeight = 0.2f;

        #endregion

        #region Default Values

        /// <summary>
        /// Used when a texture cannot be analyzed, and as the base score for sparse textures.
        /// Must match DEFAULT_COMPLEXITY_SCORE in TextureAnalysisCommon.hlsl.
        /// </summary>
        public const float DefaultComplexityScore = 0.5f;

        /// <summary>
        /// Emission textures tend to score low, but their glow detail needs more resolution than
        /// the raw score suggests. Their score is divided by this value to raise it, which only
        /// works while the value stays below one.
        /// </summary>
        public const float EmissionScoreBoostDivisor = 0.9f;

        #endregion

        #region Alpha Detection

        /// <summary>
        /// A pixel counts as transparent when its 8-bit alpha is below this value. The value sits
        /// just under full opacity so that nearly opaque pixels do not force an alpha format.
        /// </summary>
        public const byte SignificantAlphaThreshold = 250;

        #endregion

        #region Sparse Texture Handling

        /// <summary>
        /// A texture with fewer than <see cref="MinOpaquePixelsForStandardAnalysis"/> opaque
        /// pixels gets DefaultComplexityScore * SparseTexturePenalty.
        /// Must match SPARSE_TEXTURE_PENALTY in TextureAnalysisCommon.hlsl.
        /// </summary>
        public const float SparseTexturePenalty = 0.2f;

        public const int MaxAlphaSampleCount = 10000;

        #endregion

        #region Mobile Format Selection

        /// <summary>
        /// An opaque texture gets the medium ASTC block size when
        /// complexity >= HighComplexityThreshold * MediumComplexityRatio.
        /// </summary>
        public const float MediumComplexityRatio = 0.5f;

        #endregion
    }
}
