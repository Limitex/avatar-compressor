using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    /// <summary>
    /// Output dimensions are kept to multiples of four because DXT and BC compress 4x4 blocks.
    /// </summary>
    internal sealed class TextureProcessor
    {
        private readonly int _minResolution;
        private readonly int _maxResolution;
        private readonly bool _forcePowerOfTwo;
        private readonly ITextureResizer _resizer;

        // The backend preference has no default value. Production code reads it from
        // TextureCompressorPreferences, and tests have to choose a backend explicitly so their
        // results are deterministic.
        public TextureProcessor(
            int minResolution,
            int maxResolution,
            bool forcePowerOfTwo,
            ResizeBackendPreference resizeBackendPreference
        )
        {
            _minResolution = minResolution;
            _maxResolution = maxResolution;
            _forcePowerOfTwo = forcePowerOfTwo;
            _resizer = AreaAverageResizerFactory.Create(resizeBackendPreference);
        }

        /// <summary>
        /// Keeps the source size, rounded up to multiples of four, when the divisor is 1 and the
        /// source fits within the maximum resolution. Otherwise returns the recommended resolution.
        /// </summary>
        private (int Width, int Height) CalculateResizeDimensions(
            Texture2D source,
            TextureAnalysisResult analysis
        )
        {
            if (
                analysis.RecommendedDivisor <= 1
                && source.width <= _maxResolution
                && source.height <= _maxResolution
            )
            {
                return (EnsureMultipleOf4(source.width), EnsureMultipleOf4(source.height));
            }

            return (analysis.RecommendedResolution.x, analysis.RecommendedResolution.y);
        }

        /// <summary>
        /// Rounds up to the next multiple of four. The result is never below four.
        /// </summary>
        private static int EnsureMultipleOf4(int dimension)
        {
            return Mathf.Max(4, ((dimension + 3) / 4) * 4);
        }

        /// <summary>
        /// Divides the size by the divisor, clamps it to the minimum and maximum resolution, and
        /// then rounds it to a power of two or to a multiple of four.
        /// </summary>
        public Vector2Int CalculateNewDimensions(int width, int height, int divisor)
        {
            int newWidth = Mathf.Max(width / divisor, _minResolution);
            int newHeight = Mathf.Max(height / divisor, _minResolution);

            newWidth = Mathf.Min(newWidth, _maxResolution);
            newHeight = Mathf.Min(newHeight, _maxResolution);

            if (_forcePowerOfTwo)
            {
                newWidth = Mathf.ClosestPowerOfTwo(newWidth);
                newHeight = Mathf.ClosestPowerOfTwo(newHeight);

                if (newWidth > _maxResolution)
                    newWidth = Mathf.ClosestPowerOfTwo(_maxResolution / 2) * 2;
                if (newHeight > _maxResolution)
                    newHeight = Mathf.ClosestPowerOfTwo(_maxResolution / 2) * 2;
            }
            else
            {
                newWidth = EnsureMultipleOf4(newWidth);
                newHeight = EnsureMultipleOf4(newHeight);
            }

            return new Vector2Int(newWidth, newHeight);
        }

        /// <summary>
        /// Resizes one texture while holding the RenderTexture lock. A normal map is always
        /// resized into output marked linear, because it holds vectors and its compressed formats
        /// like BC5 are sampled without sRGB decoding.
        /// </summary>
        /// <returns>A new readable RGBA32 Texture2D, or null if resize failed.</returns>
        public Texture2D ResizeSingle(
            Texture2D source,
            TextureAnalysisResult analysis,
            bool isNormalMap
        )
        {
            lock (TextureReadback.RenderTextureLock)
            {
                try
                {
                    var (newWidth, newHeight) = CalculateResizeDimensions(source, analysis);
                    return _resizer.Resize(
                        source,
                        newWidth,
                        newHeight,
                        forceLinearOutput: isNormalMap
                    );
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning(
                        $"[Texture Compressor] Failed to resize texture '{source.name}': {e.Message}"
                    );
                    return null;
                }
            }
        }

        /// <summary>
        /// Returns the pixels of one texture. A texture that is not readable, or that holds sRGB
        /// data, is read back from the GPU through a linear RenderTexture. The hardware then
        /// decodes sRGB to linear, which matches what the GPU analysis backend gets by binding
        /// sRGB textures directly. The temporary texture is destroyed right away to keep peak
        /// memory low.
        /// </summary>
        public Color[] GetReadablePixelsSingle(Texture2D texture)
        {
            if (texture == null)
                return new Color[0];

            // sRGB textures must go through the blit path for consistent linear decode.
            if (texture.isReadable && !texture.isDataSRGB)
            {
                try
                {
                    return texture.GetPixels();
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning(
                        $"[Texture Compressor] Failed to read pixels from readable texture: {e.Message}"
                    );
                    return new Color[0];
                }
            }

            var readable = TextureReadback.BlitToReadable(
                texture,
                RenderTextureReadWrite.Linear,
                linearFlag: true
            );
            if (readable == null)
                return new Color[0];
            try
            {
                return readable.GetPixels();
            }
            finally
            {
                Object.DestroyImmediate(readable);
            }
        }
    }
}
