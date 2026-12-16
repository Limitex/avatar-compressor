namespace dev.limitex.avatar.compressor.editor.texture
{
    internal static class AreaAverageResizerFactory
    {
        // The backend preference has no default value. Production code reads it from
        // TextureCompressorPreferences, and tests have to choose a backend explicitly so their
        // results are deterministic.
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
