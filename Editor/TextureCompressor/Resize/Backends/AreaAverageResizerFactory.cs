namespace dev.limitex.avatar.compressor.editor.texture
{
    internal static class AreaAverageResizerFactory
    {
        // No default for the backend preference: production call sites resolve
        // it from TextureCompressorPreferences, and tests must pick
        // deterministically.
        public static ITextureResizer Create(ResizeBackendPreference backendPreference)
        {
            if (
                backendPreference != ResizeBackendPreference.CPU
                && GpuAreaAverageResizer.IsGpuUsable(out var shader)
            )
            {
                return new GpuAreaAverageResizer(shader, new CpuAreaAverageResizer());
            }

            return new CpuAreaAverageResizer();
        }

        public static bool SelectsGpu(ResizeBackendPreference backendPreference)
        {
            return backendPreference != ResizeBackendPreference.CPU
                && GpuAreaAverageResizer.IsGpuUsable(out _);
        }
    }
}
