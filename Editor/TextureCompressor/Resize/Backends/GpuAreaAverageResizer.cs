using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    /// <summary>
    /// Resizes with a compute shader that does separable two-pass area averaging. Sources are
    /// bound directly as shader resources, so the hardware does the sRGB decode. The comment in
    /// ResizeOnGpu explains why no Graphics.Blit pass may be added before the dispatch.
    /// Point-filtered sources and same-size targets go to the CPU fallback.
    /// </summary>
    internal sealed class GpuAreaAverageResizer : ITextureResizer
    {
        private const string ShaderPath =
            "Packages/dev.limitex.avatar-compressor/"
            + "Editor/TextureCompressor/Resize/Shaders/AreaAverageResize.compute";

        private const string KernelHorizontalName = "AreaAverageHorizontal";
        private const string KernelVerticalName = "AreaAverageVertical";

        private const int ThreadGroupSize = 16;

        private readonly ComputeShader _shader;
        private readonly int _kernelHorizontal;
        private readonly int _kernelVertical;
        private readonly ITextureResizer _fallback;

        /// <summary>
        /// The fallback handles Point-filtered sources, same-size targets and textures that fail
        /// on the GPU. Tests pass null to turn the fallback off. The GPU pipeline then also runs
        /// for same-size targets, and Point-filtered sources and GPU failures return null.
        /// </summary>
        public GpuAreaAverageResizer(ComputeShader shader, ITextureResizer fallback)
        {
            _shader = shader;
            _kernelHorizontal = shader.FindKernel(KernelHorizontalName);
            _kernelVertical = shader.FindKernel(KernelVerticalName);
            _fallback = fallback;
        }

        /// <summary>
        /// Checks without throwing whether the GPU path can run. The factory's Create and
        /// SelectsGpu both call it, so the preferences window shows the backend that Create picks.
        /// </summary>
        internal static bool IsGpuUsable(out ComputeShader shader)
        {
            shader = null;

            if (
                !SystemInfo.supportsComputeShaders
                || ComputeShaderSupport.IsUnreliableComputeRenderer()
            )
                return false;

            return ComputeShaderSupport.TryLoadCompiledShader(
                ShaderPath,
                out shader,
                KernelHorizontalName,
                KernelVerticalName
            );
        }

        /// <summary>
        /// If the GPU resize fails for a texture, for example because a RenderTexture cannot be
        /// allocated, this logs a warning and uses the CPU fallback when one was given.
        /// </summary>
        public Texture2D Resize(
            Texture2D source,
            int targetWidth,
            int targetHeight,
            bool forceLinearOutput
        )
        {
            if (source == null)
                return null;

            // Point-filtered sources use nearest neighbor. The kernels do not implement it, so
            // these sources go to the CPU fallback.
            if (source.filterMode == FilterMode.Point)
            {
                return _fallback?.Resize(source, targetWidth, targetHeight, forceLinearOutput);
            }

            // A same-size target only needs a readable copy. The CPU fallback copies the bytes
            // exactly, which is cheaper than two full-resolution float RenderTextures, two
            // dispatches and a readback. This case is common because the service also resizes
            // textures that only get a new format.
            if (targetWidth == source.width && targetHeight == source.height && _fallback != null)
            {
                return _fallback.Resize(source, targetWidth, targetHeight, forceLinearOutput);
            }

            var result = ResizeOnGpu(source, targetWidth, targetHeight, forceLinearOutput);
            if (result == null && _fallback != null)
            {
                Debug.LogWarning(
                    $"[Texture Compressor] GPU resize failed for '{source.name}'; "
                        + "falling back to CPU area averaging"
                );
                result = _fallback.Resize(source, targetWidth, targetHeight, forceLinearOutput);
            }
            return result;
        }

        private Texture2D ResizeOnGpu(
            Texture2D source,
            int targetWidth,
            int targetHeight,
            bool forceLinearOutput
        )
        {
            int srcW = source.width;
            int srcH = source.height;

            float scaleX = (float)srcW / targetWidth;
            float scaleY = (float)srcH / targetHeight;

            RenderTexture intermediateRT = null;
            RenderTexture outputRT = null;

            try
            {
                // Reading an sRGB texture through the shader resource view decodes it to linear in
                // hardware, which puts the averaging in linear space. When the output stays sRGB,
                // the shader encodes the result back to sRGB so the readback bytes use the
                // source's encoding.
                // The source has to stay bound directly. A Graphics.Blit pass must not be added
                // before the dispatch, because editor GUI activity can make compute reads of a
                // RenderTexture written by Blit return zeros, for example when VRCFury repaints
                // its progress window synchronously during a play-mode build. The output then
                // turns black without an exception, so the CPU fallback never runs.
                // RenderTextures written by the kernels, like the intermediate and output below,
                // are not affected.
                bool isSRGB = source.isDataSRGB;
                bool outputSRGB = isSRGB && !forceLinearOutput;

                // The intermediate holds linear values. Half precision keeps the rounding error
                // well below the smallest 8-bit sRGB step, and 8-bit linear storage would cause
                // banding in dark areas.
                intermediateRT = CreateUAVRenderTexture(
                    targetWidth,
                    srcH,
                    RenderTextureFormat.ARGBHalf
                );
                if (intermediateRT == null)
                    return null;
                // The vertical kernel writes saturated, already-encoded values, so an 8-bit UNORM
                // store loses nothing over a float surface and quarters the ReadPixels bandwidth.
                outputRT = CreateUAVRenderTexture(
                    targetWidth,
                    targetHeight,
                    RenderTextureFormat.ARGB32
                );
                if (outputRT == null)
                    return null;

                _shader.SetInt("_SrcWidth", srcW);
                _shader.SetInt("_SrcHeight", srcH);
                _shader.SetInt("_DstWidth", targetWidth);
                _shader.SetInt("_DstHeight", targetHeight);
                _shader.SetFloat("_ScaleX", scaleX);
                _shader.SetFloat("_ScaleY", scaleY);
                _shader.SetInt("_ReencodeSRGB", outputSRGB ? 1 : 0);

                _shader.SetTexture(_kernelHorizontal, "_SourceTexture", source);
                _shader.SetTexture(_kernelHorizontal, "_IntermediateTexture", intermediateRT);
                _shader.Dispatch(
                    _kernelHorizontal,
                    CeilDiv(targetWidth, ThreadGroupSize),
                    CeilDiv(srcH, ThreadGroupSize),
                    1
                );

                _shader.SetTexture(_kernelVertical, "_IntermediateRead", intermediateRT);
                _shader.SetTexture(_kernelVertical, "_OutputTexture", outputRT);
                _shader.Dispatch(
                    _kernelVertical,
                    CeilDiv(targetWidth, ThreadGroupSize),
                    CeilDiv(targetHeight, ThreadGroupSize),
                    1
                );

                var result = TextureReadback.ReadbackToTexture2D(
                    outputRT,
                    targetWidth,
                    targetHeight,
                    mipChain: source.mipmapCount > 1,
                    linear: !outputSRGB
                );
                TextureReadback.CopyTextureSettings(source, result);
                return result;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning(
                    $"[Texture Compressor] GPU area average resize failed for '{source.name}': {e.Message}"
                );
                return null;
            }
            finally
            {
                DestroyRT(intermediateRT);
                DestroyRT(outputRT);
            }
        }

        private static RenderTexture CreateUAVRenderTexture(
            int width,
            int height,
            RenderTextureFormat format
        )
        {
            var rt = new RenderTexture(width, height, 0, format, RenderTextureReadWrite.Linear);
            rt.enableRandomWrite = true;
            if (!rt.Create())
            {
                Debug.LogWarning(
                    $"[Texture Compressor] Failed to allocate {width}x{height} UAV RenderTexture"
                );
                Object.DestroyImmediate(rt);
                return null;
            }
            return rt;
        }

        private static int CeilDiv(int a, int b)
        {
            return (a + b - 1) / b;
        }

        private static void DestroyRT(RenderTexture rt)
        {
            if (rt == null)
                return;
            try
            {
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning(
                    $"[Texture Compressor] Failed to destroy RenderTexture: {e.Message}"
                );
            }
        }
    }
}
