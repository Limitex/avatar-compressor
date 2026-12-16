using dev.limitex.avatar.compressor.editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace dev.limitex.avatar.compressor.tests
{
    /// <summary>
    /// Shared Assert.Ignore guard for tests that require trustworthy GPU
    /// compute results.
    /// </summary>
    internal static class GpuTestGuard
    {
        /// <summary>
        /// Skips the running test unless real GPU hardware with compute shader support is
        /// available. Besides the production denylist, this also skips any OpenGL Core device
        /// whose name contains "Mesa". That can skip some real GPUs too, which is acceptable for
        /// parity tests because a skipped test cannot report a false failure.
        /// </summary>
        public static void RequireRealGpu()
        {
            if (!SystemInfo.supportsComputeShaders)
            {
                Assert.Ignore("Compute shaders not supported on this platform");
            }

            var deviceName = SystemInfo.graphicsDeviceName ?? "";
            bool bareMesa =
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.OpenGLCore
                && deviceName.Contains("Mesa");
            if (ComputeShaderSupport.IsUnreliableComputeRenderer() || bareMesa)
            {
                Assert.Ignore(
                    $"Software renderer detected ({deviceName}); requires real GPU hardware"
                );
            }
        }
    }
}
