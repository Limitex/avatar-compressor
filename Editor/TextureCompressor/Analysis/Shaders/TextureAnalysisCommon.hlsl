// Constants, bindings and helpers shared by the texture analysis kernels.

#ifndef TEXTURE_ANALYSIS_COMMON_INCLUDED
#define TEXTURE_ANALYSIS_COMMON_INCLUDED

// These values must match AnalysisConstants.cs.

#define ALPHA_THRESHOLD 0.1
#define GLCM_LEVELS 16
#define DCT_BLOCK_SIZE 8
#define HISTOGRAM_BINS 256
#define PERCEPTUAL_BLOCK_SIZE 4
#define DETAIL_DENSITY_BLOCK_SIZE 16
#define NORMAL_MAP_SAMPLE_STEP 2
#define MIN_ANALYSIS_DIMENSION 8
#define MIN_NORMAL_MAP_DIMENSION 4
#define MIN_OPAQUE_PIXELS 100
#define DEFAULT_COMPLEXITY_SCORE 0.5
#define EPSILON 0.0001
#define DETAIL_DENSITY_MIN_THRESHOLD 0.005
#define DETAIL_DENSITY_VARIANCE_MULTIPLIER 0.5
#define DCT_HIGH_FREQ_THRESHOLD 2

// Must match GpuAnalysisBackend.GetStrategyIndex.
#define STRATEGY_FAST 0
#define STRATEGY_HIGH_ACCURACY 1
#define STRATEGY_PERCEPTUAL 2
#define STRATEGY_COMBINED 3

// Must match AnalysisConstants.SparseTexturePenalty.
#define SPARSE_TEXTURE_PENALTY 0.2

// Must match AnalysisConstants.SobelSamplingDenominator and
// EdgeDensitySamplingDenominator, which ImageMath uses on the CPU.
#define SOBEL_SAMPLING_DENOMINATOR 256
#define EDGE_DENSITY_SAMPLING_DENOMINATOR 128

// Float sums are accumulated as value * FIXED_POINT_SCALE in a uint, because
// InterlockedAdd only works on integers. A larger scale keeps more precision but leaves
// less room before the uint wraps. Color variance adds at most 3.0 per pixel, so
// 3.0 * FIXED_POINT_SCALE * AnalysisConstants.MaxSampledPixels has to stay below 2^32.
// Re-check that product before raising the scale or the sample limit.
#define FIXED_POINT_SCALE 4000.0

Texture2D<float4> _InputTexture;
SamplerState sampler_InputTexture;

uint _Width;        // Sampled analysis width
uint _Height;       // Sampled analysis height
uint _SourceWidth;  // Original texture width (for nearest-neighbor sampling)
uint _SourceHeight; // Original texture height
uint _IsNormalMap;

// CombineResults writes the score to index 0, which GpuBufferLayout.ResultIdxScore must match.
RWStructuredBuffer<float> _ResultBuffer;

RWStructuredBuffer<uint> _IntermediateBuffer;

// Intermediate buffer layout. GpuBufferLayout.cs repeats the indices and the size that the
// C# side reads, so change both files together.

// Fast strategy
#define IDX_SOBEL_SUM           0
#define IDX_SOBEL_COUNT         1
#define IDX_SPATIAL_ROW_SUM     2
#define IDX_SPATIAL_ROW_COUNT   3
#define IDX_SPATIAL_COL_SUM     4
#define IDX_SPATIAL_COL_COUNT   5
#define IDX_COLOR_SUM_R         6
#define IDX_COLOR_SUM_G         7
#define IDX_COLOR_SUM_B         8
#define IDX_COLOR_VALID_COUNT   9
#define IDX_COLOR_VARIANCE_SUM  10

// HighAccuracy strategy
#define IDX_DCT_HIGH_FREQ       11
#define IDX_DCT_TOTAL_ENERGY    12
#define IDX_GLCM_MATRIX         13   // GLCM_LEVELS * GLCM_LEVELS cells
#define IDX_GLCM_PAIRS          269
#define IDX_ENTROPY_HISTOGRAM   270  // HISTOGRAM_BINS bins
#define IDX_ENTROPY_VALID_COUNT 526
#define IDX_ENTROPY_RESULT      527

// Perceptual strategy
#define IDX_BLOCK_VAR_SUM       528
#define IDX_BLOCK_VAR_COUNT     529
#define IDX_EDGE_SUM            530
#define IDX_EDGE_COUNT          531
#define IDX_DETAIL_BLOCKS       532
#define IDX_DETAIL_TOTAL        533

// Normal map
#define IDX_NORMAL_VAR_SUM      534
#define IDX_NORMAL_VAR_COUNT    535

// Common
#define IDX_OPAQUE_COUNT        536

#define INTERMEDIATE_BUFFER_SIZE 537

// Reads the source texel nearest to a sampled-space coordinate. The index math must match
// PixelSampler.SampleIfNeeded so both backends see the same pixels. sRGB textures need no
// conversion here, because *_SRGB views decode to linear in hardware, even for Load().
float4 SamplePixel(uint sx, uint sy)
{
    float xStep = (float)_SourceWidth / (float)_Width;
    float yStep = (float)_SourceHeight / (float)_Height;
    int srcX = min((int)(sx * xStep), (int)_SourceWidth - 1);
    int srcY = min((int)(sy * yStep), (int)_SourceHeight - 1);
    return _InputTexture.Load(int3(srcX, srcY, 0));
}

// Rec.709 luminance
float ToGrayscale(float3 rgb)
{
    return dot(rgb, float3(0.2126, 0.7152, 0.0722));
}

bool IsTransparent(float4 pixel)
{
    return pixel.a < ALPHA_THRESHOLD;
}

// Returns the flat normal (0, 0, 1) for a zero-length vector, like
// NormalMapAnalyzer.DecodeNormal on the CPU.
float3 SafeNormalize(float3 v)
{
    float len = length(v);
    return len > EPSILON ? v / len : float3(0, 0, 1);
}

// Maps the value the way MathUtils.NormalizeWithPercentile does.
float NormalizeWithPercentile(float value, float low, float high)
{
    float range = high - low;
    return range > EPSILON ? saturate((value - low) / range) : 0.0;
}

// Adds a float to a fixed-point accumulator, rounded to the nearest step. Negative values
// are clamped to zero, because casting a negative float to uint is undefined and rounding
// can push a value such as a Welford variance slightly below zero.
void AtomicAddFixed(uint index, float value)
{
    uint fixedVal = (uint)(max(0.0, value) * FIXED_POINT_SCALE + 0.5);
    uint dummy;
    InterlockedAdd(_IntermediateBuffer[index], fixedVal, dummy);
}

void AtomicIncrement(uint index)
{
    uint dummy;
    InterlockedAdd(_IntermediateBuffer[index], 1u, dummy);
}

void AtomicAddUint(uint index, uint value)
{
    uint dummy;
    InterlockedAdd(_IntermediateBuffer[index], value, dummy);
}

float ReadFixed(uint index)
{
    return (float)_IntermediateBuffer[index] / FIXED_POINT_SCALE;
}

float ReadUint(uint index)
{
    return (float)_IntermediateBuffer[index];
}

#endif // TEXTURE_ANALYSIS_COMMON_INCLUDED
