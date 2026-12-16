using dev.limitex.avatar.compressor.editor.texture;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    internal static class NormalMapTestTextureFactory
    {
        /// <summary>
        /// Every pixel is (128, 128, 255, 255), the RGB encoding of the normal (0, 0, 1).
        /// </summary>
        public static Texture2D CreateFlat(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(128, 128, 255, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Normals tilt outward from the center. Outside the inscribed circle they lie in the XY
        /// plane with Z at 0.
        /// </summary>
        public static Texture2D CreateSphere(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];
            float center = size / 2f;
            float radius = size / 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - center) / radius;
                    float ny = (y - center) / radius;
                    float lenSq = nx * nx + ny * ny;

                    float nz;
                    if (lenSq <= 1f)
                    {
                        nz = Mathf.Sqrt(1f - lenSq);
                    }
                    else
                    {
                        float len = Mathf.Sqrt(lenSq);
                        nx /= len;
                        ny /= len;
                        nz = 0f;
                    }

                    pixels[y * size + x] = EncodeNormalRGB(nx, ny, nz);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// X grows linearly from a negative value in the left column to the same positive value in
        /// the right column, and Y is 0.
        /// </summary>
        public static Texture2D CreateGradient(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float t = (float)x / (size - 1);
                    float nx = Mathf.Lerp(-0.5f, 0.5f, t);
                    float nz = Mathf.Sqrt(1f - nx * nx);
                    pixels[y * size + x] = EncodeNormalRGB(nx, 0f, nz);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Adjacent pixels alternate between two normals that tilt in opposite directions.
        /// </summary>
        public static Texture2D CreateChecker(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool even = ((x + y) % 2) == 0;
                    float nx = even ? 0.3f : -0.3f;
                    float ny = even ? 0.2f : -0.2f;
                    float nz = Mathf.Sqrt(1f - nx * nx - ny * ny);
                    pixels[y * size + x] = EncodeNormalRGB(nx, ny, nz);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Every pixel holds the same steep normal, tilted far toward +X so that Z is small.
        /// </summary>
        public static Texture2D CreateExtremeAngle(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];

            for (int i = 0; i < pixels.Length; i++)
            {
                float nx = 0.9f;
                float ny = 0.1f;
                float nz = Mathf.Sqrt(1f - nx * nx - ny * ny);
                pixels[i] = EncodeNormalRGB(nx, ny, nz);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Every pixel holds the same back-facing normal with negative Z, which only an
        /// object-space normal map can contain.
        /// </summary>
        public static Texture2D CreateNegativeZ(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];

            for (int i = 0; i < pixels.Length; i++)
            {
                float nx = 0.2f;
                float ny = 0.3f;
                float nz = -Mathf.Sqrt(1f - nx * nx - ny * ny);
                pixels[i] = EncodeNormalRGB(nx, ny, nz);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Object-space normals whose Z is positive on even rows and negative on odd rows.
        /// </summary>
        public static Texture2D CreateMixedZ(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / size) * 0.4f - 0.2f;
                    float ny = ((float)y / size) * 0.4f - 0.2f;
                    float zMag = Mathf.Sqrt(1f - nx * nx - ny * ny);
                    float nz = (y % 2 == 0) ? zMag : -zMag;
                    pixels[y * size + x] = EncodeNormalRGB(nx, ny, nz);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// A flat normal in the DXTnm AG layout, which stores X in alpha and Y in green and sets
        /// red and blue to 255.
        /// </summary>
        public static Texture2D CreateFlatAG(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 128, 255, 128);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// The XY of CreateSphere stored in the DXTnm AG layout, with red and blue at 255.
        /// </summary>
        public static Texture2D CreateSphereAG(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];
            float center = size / 2f;
            float radius = size / 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - center) / radius;
                    float ny = (y - center) / radius;
                    float lenSq = nx * nx + ny * ny;

                    if (lenSq > 1f)
                    {
                        float len = Mathf.Sqrt(lenSq);
                        nx /= len;
                        ny /= len;
                    }

                    byte encodedX = (byte)Mathf.Clamp((nx * 0.5f + 0.5f) * 255f, 0f, 255f);
                    byte encodedY = (byte)Mathf.Clamp((ny * 0.5f + 0.5f) * 255f, 0f, 255f);
                    pixels[y * size + x] = new Color32(255, encodedY, 255, encodedX);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Gentle bumps tilted about 8 degrees at most, stored the way Unity imports a DXTnm normal
        /// map. Red is 255, green and blue both hold Y, and alpha holds X. Blue drifts up to 6 away
        /// from green, as block compression leaves it.
        /// </summary>
        public static Texture2D CreateUnityImportedGentleBumpsAG(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = 0.1f * Mathf.Sin(2f * Mathf.PI * 3f * x / size);
                    float ny = 0.1f * Mathf.Sin(2f * Mathf.PI * 3f * y / size);
                    var n = new Vector3(nx, ny, 1f).normalized;
                    byte encodedX = (byte)Mathf.Clamp((n.x * 0.5f + 0.5f) * 255f, 0f, 255f);
                    byte encodedY = (byte)Mathf.Clamp((n.y * 0.5f + 0.5f) * 255f, 0f, 255f);
                    int drift = ((x + y) % 7 - 3) * 2;
                    byte encodedB = (byte)Mathf.Clamp(encodedY + drift, 0, 255);
                    pixels[y * size + x] = new Color32(255, encodedY, encodedB, encodedX);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// The same texture as CreateSphereAG with red and blue set to the given values. It tests
        /// AG detection when red and blue do not hold the usual DXTnm value of 255.
        /// </summary>
        public static Texture2D CreateSphereAGWithCustomRB(
            int size,
            byte rValue,
            byte bValue,
            bool linear = true
        )
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];
            float center = size / 2f;
            float radius = size / 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - center) / radius;
                    float ny = (y - center) / radius;
                    float lenSq = nx * nx + ny * ny;

                    if (lenSq > 1f)
                    {
                        float len = Mathf.Sqrt(lenSq);
                        nx /= len;
                        ny /= len;
                    }

                    byte encodedX = (byte)Mathf.Clamp((nx * 0.5f + 0.5f) * 255f, 0f, 255f);
                    byte encodedY = (byte)Mathf.Clamp((ny * 0.5f + 0.5f) * 255f, 0f, 255f);
                    pixels[y * size + x] = new Color32(rValue, encodedY, bValue, encodedX);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// A flat normal in the RG layout, which stores X in red and Y in green. Blue is 0 and
        /// alpha is 255.
        /// </summary>
        public static Texture2D CreateFlatRG(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(128, 128, 0, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Every pixel is (128, 128, 128). An 8-bit channel cannot encode exactly 0, so each
        /// channel decodes to about 0.004 and the stored vector has almost no length.
        /// Preprocessing rebuilds Z from X and Y, which turns it into a nearly flat normal.
        /// </summary>
        public static Texture2D CreateDegenerate(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(128, 128, 128, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Flat RGB normals whose alpha works as a cutout mask. Alpha is 128 in the left half and
        /// 255 in the right half.
        /// </summary>
        public static Texture2D CreateWithAlpha(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    byte alpha = (byte)((x < size / 2) ? 128 : 255);
                    pixels[y * size + x] = new Color32(128, 128, 255, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// The XY of CreateSphere stored in the RG layout. Blue is 0 and alpha is 255.
        /// </summary>
        public static Texture2D CreateSphereRG(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];
            float center = size / 2f;
            float radius = size / 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - center) / radius;
                    float ny = (y - center) / radius;
                    float lenSq = nx * nx + ny * ny;

                    if (lenSq > 1f)
                    {
                        float len = Mathf.Sqrt(lenSq);
                        nx /= len;
                        ny /= len;
                    }

                    byte encodedX = (byte)Mathf.Clamp((nx * 0.5f + 0.5f) * 255f, 0f, 255f);
                    byte encodedY = (byte)Mathf.Clamp((ny * 0.5f + 0.5f) * 255f, 0f, 255f);
                    pixels[y * size + x] = new Color32(encodedX, encodedY, 0, 255);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// X and Y follow a short-period sine wave along the diagonal, so neighboring pixels
        /// differ a lot.
        /// </summary>
        public static Texture2D CreateHighFrequency(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float freq = 32f;
                    float amplitude = 0.3f;
                    float angle = (x + y) / (float)size * freq * Mathf.PI;
                    float nx = Mathf.Sin(angle) * amplitude;
                    float ny = Mathf.Cos(angle) * amplitude;
                    float nz = Mathf.Sqrt(Mathf.Max(0.01f, 1f - nx * nx - ny * ny));
                    float len = Mathf.Sqrt(nx * nx + ny * ny + nz * nz);
                    pixels[y * size + x] = EncodeNormalRGB(nx / len, ny / len, nz / len);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Flat cells on a 4 by 4 grid. The normals on either side of a cell border tilt 45 degrees
        /// in opposite directions, so the normal turns by 90 degrees across the border.
        /// </summary>
        public static Texture2D CreateSharpEdge(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int gridSize = size / 4;
                    if (gridSize < 1)
                        gridSize = 1;
                    int gx = x % gridSize;
                    int gy = y % gridSize;
                    int edgeThreshold = gridSize / 8;
                    if (edgeThreshold < 1)
                        edgeThreshold = 1;
                    bool isHEdge = gy < edgeThreshold || gy > gridSize - edgeThreshold;
                    bool isVEdge = gx < edgeThreshold || gx > gridSize - edgeThreshold;

                    float nx = 0f,
                        ny = 0f,
                        nz = 1f;
                    if (isHEdge && !isVEdge)
                    {
                        float sign = gy < gridSize / 2 ? 1f : -1f;
                        nx = 0f;
                        ny = 0.7f * sign;
                        nz = 0.7f;
                        float len = Mathf.Sqrt(nx * nx + ny * ny + nz * nz);
                        ny /= len;
                        nz /= len;
                    }
                    else if (isVEdge && !isHEdge)
                    {
                        float sign = gx < gridSize / 2 ? 1f : -1f;
                        nx = 0.7f * sign;
                        ny = 0f;
                        nz = 0.7f;
                        float len = Mathf.Sqrt(nx * nx + ny * ny + nz * nz);
                        nx /= len;
                        nz /= len;
                    }
                    pixels[y * size + x] = EncodeNormalRGB(nx, ny, nz);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Object-space normals for the front and back of a sphere. Rows above the center face
        /// backward with negative Z, and pixels near the rim point straight back.
        /// </summary>
        public static Texture2D CreateFullSphere(int size, bool linear = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color32[size * size];
            float center = size / 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = (x - center) / center;
                    float cy = (y - center) / center;
                    float dist = Mathf.Sqrt(cx * cx + cy * cy);

                    float nx,
                        ny,
                        nz;
                    if (dist > 0.9f)
                    {
                        nx = 0f;
                        ny = 0f;
                        nz = -1f;
                    }
                    else
                    {
                        nx = cx;
                        ny = cy;
                        float nzSq = 1f - nx * nx - ny * ny;
                        nz = nzSq > 0 ? Mathf.Sqrt(nzSq) : 0f;
                        if (cy > 0)
                            nz = -nz;
                        float len = Mathf.Sqrt(nx * nx + ny * ny + nz * nz);
                        if (len > AnalysisConstants.Epsilon)
                        {
                            nx /= len;
                            ny /= len;
                            nz /= len;
                        }
                    }
                    pixels[y * size + x] = EncodeNormalRGB(nx, ny, nz);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        public static Color32 EncodeNormal(float x, float y, float z)
        {
            return EncodeNormalRGB(x, y, z);
        }

        private static Color32 EncodeNormalRGB(float x, float y, float z)
        {
            byte r = (byte)Mathf.Clamp((x * 0.5f + 0.5f) * 255f, 0f, 255f);
            byte g = (byte)Mathf.Clamp((y * 0.5f + 0.5f) * 255f, 0f, 255f);
            byte b = (byte)Mathf.Clamp((z * 0.5f + 0.5f) * 255f, 0f, 255f);
            return new Color32(r, g, b, 255);
        }
    }
}
