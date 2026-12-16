using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    /// <summary>
    /// Packs normal map data into the channel layout that the target compression format expects.
    ///
    /// Read back through GetPixels, Unity's normal maps use these layouts:
    /// - BC5 keeps X and Y in R and G.
    /// - DXT5 and BC7 use the DXTnm layout, with X in A and Y in G. Shaders read it as .wy, the
    ///   way UnpackNormalDXT5nm in UnityCG.cginc does. BC7 can also hold X, Y and Z in RGB when
    ///   the source alpha is kept.
    /// - Uncompressed RGB and RGBA formats keep X, Y and Z in RGB.
    ///
    /// EditorUtility.CompressTexture does not convert to the DXTnm layout. It compresses the
    /// channels as they are, so the preprocessor packs them before compression:
    /// - A BC5 target gets X and Y in R and G.
    /// - A DXT5 target gets X and Y in A and G.
    /// - A BC7 target gets X and Y in A and G. When the source alpha is kept, it gets X, Y and Z
    ///   in RGB and the original alpha in A.
    /// </summary>
    internal sealed class NormalMapPreprocessor
    {
        /// <summary>
        /// Lets the caller state the source layout when the format alone does not decide it, as
        /// with BC7.
        /// </summary>
        internal enum SourceLayout
        {
            Auto,
            RG,
            AG,
            RGB,
        }

        /// <summary>
        /// Decides whether a BC7 normal map keeps the source alpha as data.
        /// </summary>
        /// <remarks>
        /// An AG-layout source stores X in alpha, and that alpha holds nothing else.
        /// An RGB-layout source stores a signed Z, and its alpha may hold real data such as a
        /// cutout mask, so BC7 output keeps it. An RG-layout source keeps its alpha when the alpha
        /// is significant.
        /// </remarks>
        public static bool ShouldPreserveSemanticAlpha(
            TextureFormat targetFormat,
            SourceLayout sourceLayout,
            bool hasSignificantAlpha
        )
        {
            bool sourceStoresExplicitSignedZ = sourceLayout == SourceLayout.RGB;
            return targetFormat == TextureFormat.BC7
                && sourceLayout != SourceLayout.AG
                && (sourceStoresExplicitSignedZ || hasSignificantAlpha);
        }

        /// <summary>
        /// Reads X and Y in the source layout, rebuilds Z for a unit-length vector, and writes the
        /// result in the layout of the target format.
        /// </summary>
        /// <param name="texture">
        /// Must be readable. A texture that is not readable is left unchanged.
        /// </param>
        /// <param name="sourceFormat">
        /// Decides the input layout when <paramref name="sourceLayout"/> is Auto.
        /// </param>
        /// <param name="preserveAlpha">
        /// When true and the target is BC7, the normal goes to RGB and the source alpha stays in A.
        /// DXT5 targets cannot keep alpha because the DXTnm layout needs A for X.
        /// </param>
        /// <param name="sourceLayout">
        /// Overrides the layout that <paramref name="sourceFormat"/> implies. Auto uses the format.
        /// </param>
        public void PrepareForCompression(
            Texture2D texture,
            TextureFormat sourceFormat,
            TextureFormat targetFormat,
            bool preserveAlpha = false,
            SourceLayout sourceLayout = SourceLayout.Auto
        )
        {
            if (texture == null || !texture.isReadable)
            {
                return;
            }

            var sourceChannelLayout =
                sourceLayout == SourceLayout.Auto
                    ? GetChannelLayout(sourceFormat)
                    : ToChannelLayout(sourceLayout);
            var targetLayout = GetChannelLayout(targetFormat, preserveAlpha);
            var pixels = texture.GetPixels32();

            bool isRgbSource = sourceChannelLayout == NormalChannelLayout.RGB;

            for (int i = 0; i < pixels.Length; i++)
            {
                byte sourceAlpha = pixels[i].a;

                float x,
                    y,
                    originalZ;
                ReadNormalChannels(pixels[i], sourceChannelLayout, out x, out y, out originalZ);

                float xySqr = x * x + y * y;
                float z;

                if (xySqr < 1f)
                {
                    // Z comes from x² + y² + z² = 1. The vector already has unit length and needs
                    // no separate normalization.
                    z = Mathf.Sqrt(1f - xySqr);
                    if (isRgbSource && originalZ < 0f)
                        z = -z;
                }
                else
                {
                    // Quantization can push XY outside the unit circle. Such a pixel becomes a
                    // flat normal.
                    x = 0f;
                    y = 0f;
                    z = 1f;
                }

                WriteNormalChannels(ref pixels[i], targetLayout, x, y, z, sourceAlpha);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
        }

        private enum NormalChannelLayout
        {
            /// <summary>BC5 keeps X and Y in R and G.</summary>
            RG,

            /// <summary>The DXTnm layout of DXT5 and BC7 keeps X in A and Y in G.</summary>
            AG,

            /// <summary>X, Y and Z sit in R, G and B.</summary>
            RGB,
        }

        private static NormalChannelLayout GetChannelLayout(
            TextureFormat format,
            bool preserveAlpha = false
        )
        {
            switch (format)
            {
                case TextureFormat.BC5:
                    return NormalChannelLayout.RG;

                case TextureFormat.DXT5:
                case TextureFormat.DXT5Crunched:
                    return NormalChannelLayout.AG;

                case TextureFormat.BC7:
                    return preserveAlpha ? NormalChannelLayout.RGB : NormalChannelLayout.AG;

                default:
                    return NormalChannelLayout.RGB;
            }
        }

        private static NormalChannelLayout ToChannelLayout(SourceLayout sourceLayout)
        {
            switch (sourceLayout)
            {
                case SourceLayout.RG:
                    return NormalChannelLayout.RG;
                case SourceLayout.AG:
                    return NormalChannelLayout.AG;
                case SourceLayout.RGB:
                default:
                    return NormalChannelLayout.RGB;
            }
        }

        private static void ReadNormalChannels(
            Color32 pixel,
            NormalChannelLayout layout,
            out float x,
            out float y,
            out float originalZ
        )
        {
            switch (layout)
            {
                case NormalChannelLayout.RG:
                    x = (pixel.r / 255f) * 2f - 1f;
                    y = (pixel.g / 255f) * 2f - 1f;
                    originalZ = 0f;
                    break;

                case NormalChannelLayout.AG:
                    x = (pixel.a / 255f) * 2f - 1f;
                    y = (pixel.g / 255f) * 2f - 1f;
                    originalZ = 0f;
                    break;

                case NormalChannelLayout.RGB:
                default:
                    x = (pixel.r / 255f) * 2f - 1f;
                    y = (pixel.g / 255f) * 2f - 1f;
                    originalZ = (pixel.b / 255f) * 2f - 1f;
                    break;
            }
        }

        /// <summary>
        /// The RG layout also writes Z to B, which BC5 compression ignores. The RGB layout keeps
        /// the source alpha.
        /// </summary>
        private static void WriteNormalChannels(
            ref Color32 pixel,
            NormalChannelLayout layout,
            float x,
            float y,
            float z,
            byte sourceAlpha
        )
        {
            byte encodedX = (byte)Mathf.Clamp((x * 0.5f + 0.5f) * 255f, 0f, 255f);
            byte encodedY = (byte)Mathf.Clamp((y * 0.5f + 0.5f) * 255f, 0f, 255f);
            byte encodedZ = (byte)Mathf.Clamp((z * 0.5f + 0.5f) * 255f, 0f, 255f);

            switch (layout)
            {
                case NormalChannelLayout.RG:
                    pixel.r = encodedX;
                    pixel.g = encodedY;
                    pixel.b = encodedZ;
                    pixel.a = 255;
                    break;

                case NormalChannelLayout.AG:
                    // DXTnm stores X in A and Y in G. R and B stay constant so the compressor
                    // spends its precision on G.
                    pixel.r = 255;
                    pixel.g = encodedY;
                    pixel.b = 255;
                    pixel.a = encodedX;
                    break;

                case NormalChannelLayout.RGB:
                default:
                    pixel.r = encodedX;
                    pixel.g = encodedY;
                    pixel.b = encodedZ;
                    pixel.a = sourceAlpha;
                    break;
            }
        }
    }
}
