namespace dev.limitex.avatar.compressor.editor.texture
{
    /// <summary>
    /// The parts of the shader buffer layout that the C# side reads. The indices and sizes
    /// must match the buffer layout in TextureAnalysisCommon.hlsl.
    /// </summary>
    internal static class GpuBufferLayout
    {
        // The ColorMean sums for R, G and B, followed by the pixel count.
        public const int IdxColorSumR = 6;
        public const int ColorMeanFieldCount = 4;

        // The BlockVariance sum, followed by the block count.
        public const int IdxBlockVarSum = 528;
        public const int BlockVarFieldCount = 2;

        public const int IntermediateBufferSize = 537;
        public const int ResultBufferSize = 1;

        public const int ResultIdxScore = 0;

        // Must match FIXED_POINT_SCALE in TextureAnalysisCommon.hlsl.
        public const float FixedPointScale = 4000f;

        // Must match numthreads of the kernels that are dispatched with this group size.
        public const int ThreadGroupSize = 16;
    }
}
