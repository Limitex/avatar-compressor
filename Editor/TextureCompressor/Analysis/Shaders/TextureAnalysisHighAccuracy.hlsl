// Kernels for the HighAccuracy strategy.

#ifndef TEXTURE_ANALYSIS_HIGH_ACCURACY_INCLUDED
#define TEXTURE_ANALYSIS_HIGH_ACCURACY_INCLUDED

// DctCosTable[i][j] = cos((2*i+1)*j*PI/16)
static const float DctCosTable[8][8] = {
    { 1.000000, 0.980785, 0.923880, 0.831470, 0.707107, 0.555570, 0.382683, 0.195090 },
    { 1.000000, 0.831470, 0.382683,-0.195090,-0.707107,-0.980785,-0.923880,-0.555570 },
    { 1.000000, 0.555570,-0.382683,-0.980785,-0.707107, 0.195090, 0.923880, 0.831470 },
    { 1.000000, 0.195090,-0.923880,-0.555570, 0.707107, 0.831470,-0.382683,-0.980785 },
    { 1.000000,-0.195090,-0.923880, 0.555570, 0.707107,-0.831470,-0.382683, 0.980785 },
    { 1.000000,-0.555570,-0.382683, 0.980785,-0.707107,-0.195090, 0.923880,-0.831470 },
    { 1.000000,-0.831470, 0.382683, 0.195090,-0.707107, 0.980785,-0.923880, 0.555570 },
    { 1.000000,-0.980785, 0.923880,-0.831470, 0.707107,-0.555570, 0.382683,-0.195090 }
};

static const float InvSqrt2 = 0.707107;

// One thread group handles one block, and each thread computes the DCT coefficient with
// u = tx and v = ty.
groupshared float gs_DctBlock[8][8];
groupshared uint gs_BlockInvalid;

[numthreads(8, 8, 1)]
void DctHighFreqRatio(uint3 groupId : SV_GroupID, uint3 gtid : SV_GroupThreadID)
{
    // Groups visit every _DctBlockStep-th block, like blockStep on the CPU.
    uint bx = groupId.x * _DctBlockStep;
    uint by = groupId.y * _DctBlockStep;
    uint tx = gtid.x; // u coordinate
    uint ty = gtid.y; // v coordinate

    uint blocksX = _Width / DCT_BLOCK_SIZE;
    uint blocksY = _Height / DCT_BLOCK_SIZE;

    // The stepped dispatch can overshoot the last block.
    if (bx >= blocksX || by >= blocksY)
        return;

    uint px = bx * DCT_BLOCK_SIZE + tx;
    uint py = by * DCT_BLOCK_SIZE + ty;

    if (tx == 0 && ty == 0)
        gs_BlockInvalid = 0;
    GroupMemoryBarrierWithGroupSync();

    if (px < _Width && py < _Height)
    {
        float4 pixel = SamplePixel(px, py);
        if (!_IsNormalMap && IsTransparent(pixel))
            InterlockedOr(gs_BlockInvalid, 1u);
        gs_DctBlock[ty][tx] = ToGrayscale(pixel.rgb);
    }
    else
    {
        InterlockedOr(gs_BlockInvalid, 1u);
        gs_DctBlock[ty][tx] = 0.0;
    }
    GroupMemoryBarrierWithGroupSync();

    if (gs_BlockInvalid != 0)
        return;

    float sum = 0.0;
    for (uint y = 0; y < DCT_BLOCK_SIZE; y++)
    {
        for (uint x = 0; x < DCT_BLOCK_SIZE; x++)
        {
            sum += gs_DctBlock[y][x] * DctCosTable[x][tx] * DctCosTable[y][ty];
        }
    }

    float cu = (tx == 0) ? InvSqrt2 : 1.0;
    float cv = (ty == 0) ? InvSqrt2 : 1.0;
    float coeff = 0.25 * cu * cv * sum;
    // gs_DctBlock is reused to hold the energies.
    float energy = coeff * coeff;
    gs_DctBlock[ty][tx] = energy;
    GroupMemoryBarrierWithGroupSync();

    // Thread 0 adds the block's energies to the global totals. CombineResults divides the
    // totals, so blocks are weighted by energy as in ImageMath.CalculateDctHighFrequencyRatio.
    if (tx == 0 && ty == 0)
    {
        float totalEnergy = 0.0;
        float highFreqEnergy = 0.0;
        for (uint v = 0; v < DCT_BLOCK_SIZE; v++)
        {
            for (uint u = 0; u < DCT_BLOCK_SIZE; u++)
            {
                float e = gs_DctBlock[v][u];
                totalEnergy += e;
                if (u + v > DCT_HIGH_FREQ_THRESHOLD)
                    highFreqEnergy += e;
            }
        }

        AtomicAddFixed(IDX_DCT_HIGH_FREQ, highFreqEnergy);
        AtomicAddFixed(IDX_DCT_TOTAL_ENERGY, totalEnergy);
    }
}

// Builds the gray-level co-occurrence matrix from each pixel's right and lower neighbors.
[numthreads(16, 16, 1)]
void GlcmAccumulate(uint3 id : SV_DispatchThreadID)
{
    uint x = id.x;
    uint y = id.y;

    if (x >= _Width || y >= _Height)
        return;

    float4 c = SamplePixel(x, y);
    if (!_IsNormalMap && IsTransparent(c))
        return;

    float gray = ToGrayscale(c.rgb);
    uint i = clamp((uint)(gray * (GLCM_LEVELS - 1)), 0, GLCM_LEVELS - 1);

    // Horizontal neighbor
    if (x + 1 < _Width)
    {
        float4 cRight = SamplePixel(x + 1, y);
        if (_IsNormalMap || !IsTransparent(cRight))
        {
            float grayRight = ToGrayscale(cRight.rgb);
            uint j = clamp((uint)(grayRight * (GLCM_LEVELS - 1)), 0, GLCM_LEVELS - 1);

            AtomicIncrement(IDX_GLCM_MATRIX + i * GLCM_LEVELS + j);
            AtomicIncrement(IDX_GLCM_MATRIX + j * GLCM_LEVELS + i);
            AtomicAddUint(IDX_GLCM_PAIRS, 2u);
        }
    }

    // Vertical neighbor
    if (y + 1 < _Height)
    {
        float4 cDown = SamplePixel(x, y + 1);
        if (_IsNormalMap || !IsTransparent(cDown))
        {
            float grayDown = ToGrayscale(cDown.rgb);
            uint j = clamp((uint)(grayDown * (GLCM_LEVELS - 1)), 0, GLCM_LEVELS - 1);

            AtomicIncrement(IDX_GLCM_MATRIX + i * GLCM_LEVELS + j);
            AtomicIncrement(IDX_GLCM_MATRIX + j * GLCM_LEVELS + i);
            AtomicAddUint(IDX_GLCM_PAIRS, 2u);
        }
    }
}

// Reduces the matrix to contrast, homogeneity and energy. It runs as a single group with
// one thread per matrix cell.
groupshared float gs_GlcmContrast[256];
groupshared float gs_GlcmHomogeneity[256];
groupshared float gs_GlcmEnergy[256];

[numthreads(256, 1, 1)]
void GlcmFeatures(uint3 gtid : SV_GroupThreadID)
{
    uint idx = gtid.x;
    uint pairs = _IntermediateBuffer[IDX_GLCM_PAIRS];

    // Every thread has to reach GroupMemoryBarrierWithGroupSync, so this cannot return
    // early. When pairs is 0 the arrays are zeroed and the fallback is written at the end.
    if (pairs == 0 || idx >= GLCM_LEVELS * GLCM_LEVELS)
    {
        gs_GlcmContrast[idx] = 0.0;
        gs_GlcmHomogeneity[idx] = 0.0;
        gs_GlcmEnergy[idx] = 0.0;
    }
    else
    {
        uint i = idx / GLCM_LEVELS;
        uint j = idx % GLCM_LEVELS;
        float p = (float)_IntermediateBuffer[IDX_GLCM_MATRIX + idx] / (float)pairs;
        int diff = (int)i - (int)j;

        gs_GlcmContrast[idx] = (float)(diff * diff) * p;
        gs_GlcmHomogeneity[idx] = p / (1.0 + abs((float)diff));
        gs_GlcmEnergy[idx] = p * p;
    }
    GroupMemoryBarrierWithGroupSync();

    // Tree reduction. The first stride is half of numthreads, so change them together.
    for (uint stride = 128; stride > 0; stride >>= 1)
    {
        if (idx < stride)
        {
            gs_GlcmContrast[idx] += gs_GlcmContrast[idx + stride];
            gs_GlcmHomogeneity[idx] += gs_GlcmHomogeneity[idx + stride];
            gs_GlcmEnergy[idx] += gs_GlcmEnergy[idx + stride];
        }
        GroupMemoryBarrierWithGroupSync();
    }

    // Thread 0 stores contrast, homogeneity and energy in the first three matrix slots,
    // where CombineResults reads them.
    if (idx == 0)
    {
        if (pairs == 0)
        {
            // ImageMath.CalculateGlcmFeatures returns these values when there are no pairs.
            _IntermediateBuffer[IDX_GLCM_MATRIX + 0] = 0u;
            _IntermediateBuffer[IDX_GLCM_MATRIX + 1] = (uint)(1.0 * FIXED_POINT_SCALE + 0.5);
            _IntermediateBuffer[IDX_GLCM_MATRIX + 2] = (uint)(1.0 * FIXED_POINT_SCALE + 0.5);
        }
        else
        {
            _IntermediateBuffer[IDX_GLCM_MATRIX + 0] = (uint)(gs_GlcmContrast[0] * FIXED_POINT_SCALE + 0.5);
            _IntermediateBuffer[IDX_GLCM_MATRIX + 1] = (uint)(gs_GlcmHomogeneity[0] * FIXED_POINT_SCALE + 0.5);
            _IntermediateBuffer[IDX_GLCM_MATRIX + 2] = (uint)(gs_GlcmEnergy[0] * FIXED_POINT_SCALE + 0.5);
        }
    }
}

// Builds the luminance histogram that EntropyFinalize turns into Shannon entropy.
[numthreads(16, 16, 1)]
void Entropy(uint3 id : SV_DispatchThreadID)
{
    if (id.x >= _Width || id.y >= _Height)
        return;

    float4 pixel = SamplePixel(id.x, id.y);
    if (!_IsNormalMap && IsTransparent(pixel))
        return;

    float gray = ToGrayscale(pixel.rgb);
    uint bin = clamp((uint)(gray * (HISTOGRAM_BINS - 1)), 0, HISTOGRAM_BINS - 1);
    AtomicIncrement(IDX_ENTROPY_HISTOGRAM + bin);
    AtomicIncrement(IDX_ENTROPY_VALID_COUNT);
}

// Runs as a single group with one thread per histogram bin. The entropy goes to its own
// slot, IDX_ENTROPY_RESULT.
groupshared float gs_EntropyPartial[256];

[numthreads(256, 1, 1)]
void EntropyFinalize(uint3 gtid : SV_GroupThreadID)
{
    uint idx = gtid.x;
    uint totalCount = _IntermediateBuffer[IDX_ENTROPY_VALID_COUNT];

    if (totalCount == 0 || idx >= HISTOGRAM_BINS)
    {
        gs_EntropyPartial[idx] = 0.0;
    }
    else
    {
        uint count = _IntermediateBuffer[IDX_ENTROPY_HISTOGRAM + idx];
        if (count > 0)
        {
            float prob = (float)count / (float)totalCount;
            gs_EntropyPartial[idx] = -prob * log2(prob);
        }
        else
        {
            gs_EntropyPartial[idx] = 0.0;
        }
    }
    GroupMemoryBarrierWithGroupSync();

    // This reduction works like the one in GlcmFeatures.
    for (uint stride = 128; stride > 0; stride >>= 1)
    {
        if (idx < stride)
        {
            gs_EntropyPartial[idx] += gs_EntropyPartial[idx + stride];
        }
        GroupMemoryBarrierWithGroupSync();
    }

    if (idx == 0)
    {
        _IntermediateBuffer[IDX_ENTROPY_RESULT] = (uint)(gs_EntropyPartial[0] * FIXED_POINT_SCALE + 0.5);
    }
}

#endif // TEXTURE_ANALYSIS_HIGH_ACCURACY_INCLUDED
