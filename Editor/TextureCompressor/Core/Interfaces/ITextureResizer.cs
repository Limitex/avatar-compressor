using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    /// <summary>
    /// Resizes a texture into a new readable RGBA32 <see cref="Texture2D"/>.
    /// Implementations average in linear space. They decode sRGB sources before filtering and
    /// encode the result back to sRGB afterwards, so sampling the result gives the filtered
    /// equivalent of sampling the source. Point-filtered sources are resampled with nearest
    /// neighbor, which keeps their exact texel values.
    /// </summary>
    internal interface ITextureResizer
    {
        /// <summary>
        /// Returns a new readable RGBA32 texture, or null on failure.
        /// The output keeps the source's color-space flag unless
        /// <paramref name="forceLinearOutput"/> is set. With that flag the result is not encoded
        /// back to sRGB and is marked linear. Normal maps need this because their compressed
        /// formats like BC5 are always sampled without sRGB decoding.
        /// </summary>
        Texture2D Resize(
            Texture2D source,
            int targetWidth,
            int targetHeight,
            bool forceLinearOutput
        );
    }
}
