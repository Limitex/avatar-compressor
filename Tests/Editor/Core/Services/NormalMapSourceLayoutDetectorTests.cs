using System.Collections.Generic;
using dev.limitex.avatar.compressor.editor.texture;
using NUnit.Framework;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class NormalMapSourceLayoutDetectorTests
    {
        private List<Object> _createdObjects;

        [SetUp]
        public void SetUp()
        {
            _createdObjects = new List<Object>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _createdObjects)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
            _createdObjects.Clear();
        }

        #region Resolve - Deterministic Formats

        [Test]
        public void Resolve_BC5Format_ReturnsRG()
        {
            var texture = NormalMapTestTextureFactory.CreateFlat(16);
            _createdObjects.Add(texture);

            var result = NormalMapSourceLayoutDetector.Resolve(texture, TextureFormat.BC5);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.RG, result);
        }

        [Test]
        public void Resolve_RGBA32Format_ReturnsRGB()
        {
            var texture = NormalMapTestTextureFactory.CreateFlat(16);
            _createdObjects.Add(texture);

            var result = NormalMapSourceLayoutDetector.Resolve(texture, TextureFormat.RGBA32);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.RGB, result);
        }

        [Test]
        public void Resolve_RGB24Format_ReturnsRGB()
        {
            var texture = NormalMapTestTextureFactory.CreateFlat(16);
            _createdObjects.Add(texture);

            var result = NormalMapSourceLayoutDetector.Resolve(texture, TextureFormat.RGB24);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.RGB, result);
        }

        #endregion

        #region Resolve - Ambiguous Formats (DXT5/BC7) Delegating to DetectDXTnmLike

        // These use a mixed-Z texture because only pixel detection returns RGB for DXT5 and BC7.
        // An AG texture would also pass if Resolve skipped detection and returned its AG default.
        [Test]
        public void Resolve_DXT5Format_MixedZPixels_ReturnsRGB()
        {
            var texture = NormalMapTestTextureFactory.CreateMixedZ(32);
            _createdObjects.Add(texture);

            var result = NormalMapSourceLayoutDetector.Resolve(texture, TextureFormat.DXT5);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.RGB, result);
        }

        [Test]
        public void Resolve_BC7Format_MixedZPixels_ReturnsRGB()
        {
            var texture = NormalMapTestTextureFactory.CreateMixedZ(32);
            _createdObjects.Add(texture);

            var result = NormalMapSourceLayoutDetector.Resolve(texture, TextureFormat.BC7);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.RGB, result);
        }

        [Test]
        public void Resolve_ReadableUnityImportedDXTnmWithGentleNormals_ReturnsAG()
        {
            // With gentle normals the RGB rules also match this layout.
            var texture = NormalMapTestTextureFactory.CreateUnityImportedGentleBumpsAG(64);
            _createdObjects.Add(texture);

            var result = NormalMapSourceLayoutDetector.Resolve(texture, TextureFormat.DXT5);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.AG, result);
        }

        #endregion

        #region DetectDXTnmLike - AG Layout Detection

        [Test]
        public void DetectDXTnmLike_AGLayoutTexture_ReturnsAG()
        {
            var texture = NormalMapTestTextureFactory.CreateSphereAG(32);
            _createdObjects.Add(texture);

            var result = NormalMapSourceLayoutDetector.DetectDXTnmLike(texture);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.AG, result);
        }

        [Test]
        public void DetectDXTnmLike_FlatAGLayout_ReturnsAG()
        {
            var texture = NormalMapTestTextureFactory.CreateFlatAG(32);
            _createdObjects.Add(texture);

            var result = NormalMapSourceLayoutDetector.DetectDXTnmLike(texture);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.AG, result);
        }

        #endregion

        #region DetectDXTnmLike - RG Layout Detection

        [Test]
        public void DetectDXTnmLike_RGLayoutTexture_ReturnsRG()
        {
            // RG-layout normals with B fixed at 128. B decodes to a Z near 0, so it says nothing
            // about the sign of Z and does not match the Z rebuilt from R and G.
            var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false, true);
            _createdObjects.Add(texture);
            var pixels = new Color32[32 * 32];

            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float nx = (x / 31f - 0.5f) * 1.2f;
                    float ny = (y / 31f - 0.5f) * 1.2f;
                    float lenSq = nx * nx + ny * ny;
                    if (lenSq > 1f)
                    {
                        float len = Mathf.Sqrt(lenSq);
                        nx /= len;
                        ny /= len;
                    }
                    byte encodedX = (byte)Mathf.Clamp((nx * 0.5f + 0.5f) * 255f, 0f, 255f);
                    byte encodedY = (byte)Mathf.Clamp((ny * 0.5f + 0.5f) * 255f, 0f, 255f);
                    pixels[y * 32 + x] = new Color32(encodedX, encodedY, 128, 255);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();

            var result = NormalMapSourceLayoutDetector.DetectDXTnmLike(texture);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.RG, result);
        }

        #endregion

        #region DetectDXTnmLike - RGB Layout Detection

        [Test]
        public void DetectDXTnmLike_MixedZTexture_ReturnsRGB()
        {
            var texture = NormalMapTestTextureFactory.CreateMixedZ(32);
            _createdObjects.Add(texture);

            var result = NormalMapSourceLayoutDetector.DetectDXTnmLike(texture);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.RGB, result);
        }

        [Test]
        public void DetectDXTnmLike_NegativeZTexture_ReturnsRGB()
        {
            // Object-space normals that all have negative Z. They vary across the texture, so B
            // follows the size of the Z rebuilt from R and G. A constant B, as in an RG-layout
            // texture, would not.
            var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false, true);
            _createdObjects.Add(texture);
            var pixels = new Color32[32 * 32];

            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float nx = (x / 31f - 0.5f) * 1.4f;
                    float ny = (y / 31f - 0.5f) * 1.4f;
                    float nz = -Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx - ny * ny));
                    float len = Mathf.Sqrt(nx * nx + ny * ny + nz * nz);
                    nx /= len;
                    ny /= len;
                    nz /= len;
                    pixels[y * 32 + x] = NormalMapTestTextureFactory.EncodeNormal(nx, ny, nz);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();

            var result = NormalMapSourceLayoutDetector.DetectDXTnmLike(texture);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.RGB, result);
        }

        [Test]
        public void DetectDXTnmLike_RGBWithAlpha_ReturnsRGB()
        {
            var texture = NormalMapTestTextureFactory.CreateWithAlpha(32);
            _createdObjects.Add(texture);

            var result = NormalMapSourceLayoutDetector.DetectDXTnmLike(texture);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.RGB, result);
        }

        #endregion

        #region DetectDXTnmLike - AG Without R/B Constants

        [Test]
        public void DetectDXTnmLike_AGLayoutWithoutRBConstants_ReturnsAG()
        {
            // AG-layout normals with R and B at 100, so the usual DXTnm pattern of R and B near
            // 255 is missing. The detector must still return AG.
            var texture = NormalMapTestTextureFactory.CreateSphereAGWithCustomRB(32, 100, 100);
            _createdObjects.Add(texture);

            var result = NormalMapSourceLayoutDetector.DetectDXTnmLike(texture);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.AG, result);
        }

        #endregion

        #region DetectDXTnmLike - RG Clear Advantage

        [Test]
        public void DetectDXTnmLike_RGBSphereWithOpaqueAlpha_ReturnsRG()
        {
            // An RGB tangent-space sphere with alpha at 255. B matches the Z rebuilt from R and G,
            // which counts as RGB evidence and keeps the rule for opaque RG data from deciding.
            // Reading X from alpha gives 1, so almost no pixel is a valid AG vector, and the
            // clear lead of RG over AG decides the result.
            var texture = NormalMapTestTextureFactory.CreateSphere(32);
            _createdObjects.Add(texture);

            var result = NormalMapSourceLayoutDetector.DetectDXTnmLike(texture);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.RG, result);
        }

        #endregion

        #region DetectDXTnmLike - Edge Cases

        [Test]
        public void DetectDXTnmLike_NullTexture_ReturnsAG()
        {
            var result = NormalMapSourceLayoutDetector.DetectDXTnmLike(null);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.AG, result);
        }

        #endregion

        #region Resolve - Non-Readable Fallback

        [Test]
        public void Resolve_NullOriginal_FallsBackToAG()
        {
            var result = NormalMapSourceLayoutDetector.Resolve(null, TextureFormat.DXT5);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.AG, result);
        }

        [Test]
        public void Resolve_NonReadableDXT5_FallsBackToAG()
        {
            var texture = NormalMapTestTextureFactory.CreateSphereAG(16);
            _createdObjects.Add(texture);
            texture.Apply(true, true); // makeNoLongerReadable

            var result = NormalMapSourceLayoutDetector.Resolve(texture, TextureFormat.DXT5);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.AG, result);
        }

        [Test]
        public void Resolve_NonReadableBC7_FallsBackToAG()
        {
            var texture = NormalMapTestTextureFactory.CreateSphereAG(16);
            _createdObjects.Add(texture);
            texture.Apply(true, true); // makeNoLongerReadable

            var result = NormalMapSourceLayoutDetector.Resolve(texture, TextureFormat.BC7);

            Assert.AreEqual(NormalMapPreprocessor.SourceLayout.AG, result);
        }

        #endregion
    }
}
