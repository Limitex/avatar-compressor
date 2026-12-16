using UnityEngine;

namespace dev.limitex.avatar.compressor.editor
{
    /// <summary>
    /// Helpers that read textures back from the GPU. They restore the global graphics state
    /// they change (the active RenderTexture and GL.sRGBWrite). Multi-step RenderTexture work
    /// must hold <see cref="RenderTextureLock"/>.
    /// </summary>
    internal static class TextureReadback
    {
        internal static readonly object RenderTextureLock = new object();

        /// <summary>
        /// Blits the texture into a temporary RenderTexture with the given color space and
        /// returns a readable RGBA32 copy without mipmaps, or null on failure. Sampler settings
        /// are not copied (CopyTextureSettings does that). The method takes
        /// <see cref="RenderTextureLock"/> itself, and the caller destroys the result.
        /// </summary>
        internal static Texture2D BlitToReadable(
            Texture2D source,
            RenderTextureReadWrite colorSpace,
            bool linearFlag
        )
        {
            lock (RenderTextureLock)
            {
                // Graphics.Blit changes RenderTexture.active, so the caller's active
                // RenderTexture is saved here before the blit. ReadbackToTexture2D also saves
                // the active texture, but by then it is already rt.
                var previousActive = RenderTexture.active;
                var previousSRGBWrite = GL.sRGBWrite;
                RenderTexture rt = null;
                try
                {
                    // A texture from GetTemporary would stay in Unity's pool between calls.
                    // Creating and destroying it here frees the GPU memory right away.
                    rt = new RenderTexture(
                        source.width,
                        source.height,
                        0,
                        RenderTextureFormat.ARGB32,
                        colorSpace
                    );
                    rt.Create();

                    // Writing to an sRGB RenderTexture only encodes linear values to sRGB
                    // while GL.sRGBWrite is true, whatever the texture's readWrite setting is.
                    // Editor IMGUI leaves it false. Linear RenderTextures are not affected.
                    GL.sRGBWrite = true;
                    Graphics.Blit(source, rt);

                    return ReadbackToTexture2D(
                        rt,
                        source.width,
                        source.height,
                        mipChain: false,
                        linear: linearFlag
                    );
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning(
                        $"[TextureCompressor] Failed to read back texture '{source.name}': {e.Message}"
                    );
                    return null;
                }
                finally
                {
                    GL.sRGBWrite = previousSRGBWrite;
                    RenderTexture.active = previousActive;
                    if (rt != null)
                    {
                        rt.Release();
                        Object.DestroyImmediate(rt);
                    }
                }
            }
        }

        /// <summary>
        /// Reads rt into a new RGBA32 Texture2D with ReadPixels. The active RenderTexture is
        /// restored afterwards, and the new texture is destroyed if reading fails. The caller
        /// destroys the result.
        /// </summary>
        internal static Texture2D ReadbackToTexture2D(
            RenderTexture rt,
            int width,
            int height,
            bool mipChain,
            bool linear
        )
        {
            var previous = RenderTexture.active;
            Texture2D readable = null;
            try
            {
                RenderTexture.active = rt;
                readable = new Texture2D(width, height, TextureFormat.RGBA32, mipChain, linear);
                readable.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                readable.Apply(mipChain);

                var result = readable;
                readable = null;
                return result;
            }
            finally
            {
                RenderTexture.active = previous;
                if (readable != null)
                    Object.DestroyImmediate(readable);
            }
        }

        internal static void CopyTextureSettings(Texture2D source, Texture2D dest)
        {
            dest.wrapModeU = source.wrapModeU;
            dest.wrapModeV = source.wrapModeV;
            dest.wrapModeW = source.wrapModeW;
            dest.filterMode = source.filterMode;
            dest.anisoLevel = source.anisoLevel;
        }
    }
}
