using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal static class AlphaExtractor
    {
        private const float TransparentMarker = -1f;

        /// <summary>
        /// The output arrays keep the full width and height so the spatial metrics can still
        /// look up neighbors. Transparent pixels become Color.clear and get a negative
        /// grayscale value, which <see cref="IsTransparent"/> detects.
        /// </summary>
        public static void ExtractOpaquePixels(
            Color[] pixels,
            int width,
            int height,
            out Color[] opaquePixels,
            out float[] grayscale,
            out int opaqueCount
        )
        {
            opaquePixels = new Color[pixels.Length];
            grayscale = new float[pixels.Length];
            opaqueCount = 0;

            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a >= AnalysisConstants.AlphaThreshold)
                {
                    opaquePixels[i] = pixels[i];
                    grayscale[i] =
                        pixels[i].r * 0.2126f + pixels[i].g * 0.7152f + pixels[i].b * 0.0722f;
                    opaqueCount++;
                }
                else
                {
                    opaquePixels[i] = Color.clear;
                    grayscale[i] = TransparentMarker;
                }
            }
        }

        public static bool IsTransparent(float grayscaleValue)
        {
            return grayscaleValue < 0f;
        }

        public static float[] ConvertToGrayscale(Color[] pixels)
        {
            float[] grayscale = new float[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                grayscale[i] =
                    pixels[i].r * 0.2126f + pixels[i].g * 0.7152f + pixels[i].b * 0.0722f;
            }
            return grayscale;
        }
    }
}
