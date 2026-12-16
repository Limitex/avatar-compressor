using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace dev.limitex.avatar.compressor.editor
{
    /// <summary>
    /// GPU compute availability checks shared by the backend factories, so the
    /// preferences UI and the actual backend selection cannot drift apart.
    /// </summary>
    internal static class ComputeShaderSupport
    {
        /// <summary>
        /// Software rasterizers report compute support but return unreliable results. The
        /// CPU fallback only runs when the GPU path returns null, so it cannot catch a wrong
        /// result. Only known software renderers are listed by name. "Mesa" alone is not
        /// matched, because hardware drivers on Linux are Mesa as well.
        /// </summary>
        public static bool IsUnreliableComputeRenderer()
        {
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.OpenGLCore)
                return false;

            var deviceName = SystemInfo.graphicsDeviceName ?? "";
            return deviceName.Contains("llvmpipe")
                || deviceName.Contains("softpipe")
                || deviceName.Contains("SwiftShader");
        }

        /// <summary>
        /// Loads a compute shader asset and verifies the given kernels compiled.
        /// HasKernel is false for compile-failed shader assets, which still load
        /// as non-null. On failure the shader is nulled out so callers cannot
        /// dispatch a half-valid asset.
        /// </summary>
        public static bool TryLoadCompiledShader(
            string path,
            out ComputeShader shader,
            params string[] kernels
        )
        {
            shader = AssetDatabase.LoadAssetAtPath<ComputeShader>(path);
            if (shader == null)
                return false;

            foreach (var kernel in kernels)
            {
                if (!shader.HasKernel(kernel))
                {
                    shader = null;
                    return false;
                }
            }

            return true;
        }
    }
}
