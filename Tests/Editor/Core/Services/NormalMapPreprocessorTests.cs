using System.Collections.Generic;
using dev.limitex.avatar.compressor.editor.texture;
using NUnit.Framework;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class NormalMapPreprocessorTests
    {
        private NormalMapPreprocessor _preprocessor;
        private List<Object> _createdObjects;

        [SetUp]
        public void SetUp()
        {
            _preprocessor = new NormalMapPreprocessor();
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

        #region PrepareForCompression - Null/Edge Cases

        [Test]
        public void PrepareForCompression_NullTexture_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
                _preprocessor.PrepareForCompression(null, TextureFormat.RGBA32, TextureFormat.BC5)
            );
        }

        [Test]
        public void PrepareForCompression_SameSourceAndTarget_StillProcesses()
        {
            var texture = NormalMapTestTextureFactory.CreateFlat(8);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(
                texture,
                TextureFormat.BC5,
                TextureFormat.BC5,
                sourceLayout: NormalMapPreprocessor.SourceLayout.RG
            );

            var pixels = texture.GetPixels32();
            Assert.That(pixels[0].r, Is.InRange((byte)126, (byte)130));
            Assert.That(pixels[0].g, Is.InRange((byte)126, (byte)130));
        }

        #endregion

        #region PrepareForCompression - RGB to BC5 (RG layout)

        [Test]
        public void PrepareForCompression_RGBToBC5_WritesXYToRG()
        {
            var texture = NormalMapTestTextureFactory.CreateFlat(8);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(texture, TextureFormat.RGBA32, TextureFormat.BC5);

            var pixels = texture.GetPixels32();
            Assert.That(pixels[0].r, Is.InRange((byte)126, (byte)130));
            Assert.That(pixels[0].g, Is.InRange((byte)126, (byte)130));
            Assert.AreEqual(255, pixels[0].a);
        }

        [Test]
        public void PrepareForCompression_RGBToBC5_TiltedNormal_PreservesDirection()
        {
            var texture = CreateSinglePixelTexture(192, 192, 255, 255);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(texture, TextureFormat.RGBA32, TextureFormat.BC5);

            var pixels = texture.GetPixels32();
            Assert.That(pixels[0].r, Is.GreaterThan((byte)128));
            Assert.That(pixels[0].g, Is.GreaterThan((byte)128));
        }

        #endregion

        #region PrepareForCompression - RGB to DXT5 (AG layout)

        [Test]
        public void PrepareForCompression_RGBToDXT5_WritesXToA_YToG()
        {
            var texture = NormalMapTestTextureFactory.CreateFlat(8);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(texture, TextureFormat.RGBA32, TextureFormat.DXT5);

            // The AG layout keeps R and B at 255.
            var pixels = texture.GetPixels32();
            Assert.That(pixels[0].a, Is.InRange((byte)126, (byte)130));
            Assert.That(pixels[0].g, Is.InRange((byte)126, (byte)130));
            Assert.AreEqual(255, pixels[0].r);
            Assert.AreEqual(255, pixels[0].b);
        }

        #endregion

        #region PrepareForCompression - RGB to BC7 (AG layout, no preserve alpha)

        [Test]
        public void PrepareForCompression_RGBToBC7_Default_WritesAGLayout()
        {
            var texture = NormalMapTestTextureFactory.CreateFlat(8);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(
                texture,
                TextureFormat.RGBA32,
                TextureFormat.BC7,
                preserveAlpha: false
            );

            var pixels = texture.GetPixels32();
            Assert.That(pixels[0].a, Is.InRange((byte)126, (byte)130));
            Assert.That(pixels[0].g, Is.InRange((byte)126, (byte)130));
            Assert.AreEqual(255, pixels[0].r);
            Assert.AreEqual(255, pixels[0].b);
        }

        #endregion

        #region PrepareForCompression - RGB to BC7 (RGB layout, preserve alpha)

        [Test]
        public void PrepareForCompression_RGBToBC7_PreserveAlpha_WritesRGBLayout()
        {
            var texture = NormalMapTestTextureFactory.CreateWithAlpha(8);
            _createdObjects.Add(texture);

            var originalPixels = texture.GetPixels32();
            byte originalAlpha = originalPixels[0].a;

            _preprocessor.PrepareForCompression(
                texture,
                TextureFormat.RGBA32,
                TextureFormat.BC7,
                preserveAlpha: true
            );

            var pixels = texture.GetPixels32();
            Assert.AreEqual(originalAlpha, pixels[0].a);
            Assert.That(pixels[0].r, Is.InRange((byte)126, (byte)130));
            Assert.That(pixels[0].g, Is.InRange((byte)126, (byte)130));
        }

        #endregion

        #region PrepareForCompression - AG to BC5 (cross-layout conversion)

        [Test]
        public void PrepareForCompression_AGToBC5_ReadsFromAG_WritesToRG()
        {
            var texture = NormalMapTestTextureFactory.CreateFlatAG(8);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(
                texture,
                TextureFormat.DXT5,
                TextureFormat.BC5,
                sourceLayout: NormalMapPreprocessor.SourceLayout.AG
            );

            var pixels = texture.GetPixels32();
            Assert.That(pixels[0].r, Is.InRange((byte)126, (byte)130));
            Assert.That(pixels[0].g, Is.InRange((byte)126, (byte)130));
        }

        #endregion

        #region PrepareForCompression - RG to DXT5 (cross-layout conversion)

        [Test]
        public void PrepareForCompression_RGToDXT5_ReadsFromRG_WritesToAG()
        {
            var texture = NormalMapTestTextureFactory.CreateFlatRG(8);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(
                texture,
                TextureFormat.BC5,
                TextureFormat.DXT5,
                sourceLayout: NormalMapPreprocessor.SourceLayout.RG
            );

            var pixels = texture.GetPixels32();
            Assert.That(pixels[0].a, Is.InRange((byte)126, (byte)130));
            Assert.That(pixels[0].g, Is.InRange((byte)126, (byte)130));
            Assert.AreEqual(255, pixels[0].r);
            Assert.AreEqual(255, pixels[0].b);
        }

        #endregion

        #region PrepareForCompression - Normalization

        [Test]
        public void PrepareForCompression_NormalizesOutputVectors()
        {
            var texture = NormalMapTestTextureFactory.CreateSphere(16);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(texture, TextureFormat.RGBA32, TextureFormat.BC5);

            var pixels = texture.GetPixels32();
            for (int i = 0; i < Mathf.Min(pixels.Length, 100); i++)
            {
                float x = (pixels[i].r / 255f) * 2f - 1f;
                float y = (pixels[i].g / 255f) * 2f - 1f;
                float z = (pixels[i].b / 255f) * 2f - 1f;
                float length = Mathf.Sqrt(x * x + y * y + z * z);
                // 8-bit rounding moves the length a little away from 1.
                Assert.That(
                    length,
                    Is.InRange(0.85f, 1.15f),
                    $"Pixel {i}: length={length} (x={x}, y={y}, z={z})"
                );
            }
        }

        [Test]
        public void PrepareForCompression_NearZeroXY_NormalizesToFlatNormal()
        {
            // Each channel of (128, 128, 128) decodes to about 0.004. X and Y lie inside the unit
            // circle, so Z is rebuilt from them as for any other pixel and comes out close to 1.
            // The flat-normal reset for XY outside the circle is not involved.
            var texture = NormalMapTestTextureFactory.CreateDegenerate(4);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(texture, TextureFormat.RGBA32, TextureFormat.BC5);

            var pixels = texture.GetPixels32();
            Assert.That(pixels[0].r, Is.InRange((byte)126, (byte)130));
            Assert.That(pixels[0].g, Is.InRange((byte)126, (byte)130));
            Assert.That(pixels[0].b, Is.GreaterThan((byte)200));
        }

        #endregion

        #region PrepareForCompression - Object Space Z Sign

        [Test]
        public void PrepareForCompression_NegativeZ_PreservesSign()
        {
            var texture = NormalMapTestTextureFactory.CreateNegativeZ(8);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(texture, TextureFormat.RGBA32, TextureFormat.BC5);

            var pixels = texture.GetPixels32();
            float z = (pixels[0].b / 255f) * 2f - 1f;
            Assert.That(z, Is.LessThan(0f));
        }

        [Test]
        public void PrepareForCompression_AGSource_AssumesPositiveZ()
        {
            var texture = NormalMapTestTextureFactory.CreateFlatAG(8);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(
                texture,
                TextureFormat.DXT5,
                TextureFormat.BC5,
                sourceLayout: NormalMapPreprocessor.SourceLayout.AG
            );

            var pixels = texture.GetPixels32();
            float z = (pixels[0].b / 255f) * 2f - 1f;
            // The AG layout has no Z channel, so the rebuilt Z is always positive.
            Assert.That(z, Is.GreaterThan(0f));
        }

        [Test]
        public void PrepareForCompression_RGBSource_PreservesPositiveZ()
        {
            var texture = NormalMapTestTextureFactory.CreateFlat(8);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(texture, TextureFormat.RGBA32, TextureFormat.BC5);

            var pixels = texture.GetPixels32();
            float z = (pixels[0].b / 255f) * 2f - 1f;
            Assert.That(z, Is.GreaterThan(0.9f), "Positive Z from flat normal should be preserved");
        }

        #endregion

        #region PrepareForCompression - Format-based Auto Detection

        [Test]
        public void PrepareForCompression_FromBC7_ReadsFromAGChannels()
        {
            // With no layout override, a BC7 source is read as AG. The pixel has positive X in
            // alpha and positive Y in green.
            var texture = CreateSinglePixelTexture(255, 192, 255, 192);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(texture, TextureFormat.BC7, TextureFormat.BC5);

            var pixels = texture.GetPixels32();
            Assert.That(
                pixels[0].r,
                Is.GreaterThan((byte)128),
                "X should be positive (read from A)"
            );
            Assert.That(
                pixels[0].g,
                Is.GreaterThan((byte)128),
                "Y should be positive (read from G)"
            );
        }

        [Test]
        public void PrepareForCompression_FromDXT5Crunched_ReadsFromAGChannels()
        {
            // With no layout override, a DXT5Crunched source is read as AG.
            var texture = CreateSinglePixelTexture(255, 192, 255, 192);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(
                texture,
                TextureFormat.DXT5Crunched,
                TextureFormat.BC5
            );

            var pixels = texture.GetPixels32();
            Assert.That(
                pixels[0].r,
                Is.GreaterThan((byte)128),
                "X should be positive (read from A)"
            );
            Assert.That(
                pixels[0].g,
                Is.GreaterThan((byte)128),
                "Y should be positive (read from G)"
            );
        }

        [Test]
        public void PrepareForCompression_FromBC5_RecalculatesZChannel()
        {
            // CreateFlatRG leaves B at 0, so a Z copied from B would be -1.
            var texture = NormalMapTestTextureFactory.CreateFlatRG(8);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(
                texture,
                TextureFormat.BC5,
                TextureFormat.BC5,
                sourceLayout: NormalMapPreprocessor.SourceLayout.RG
            );

            var pixels = texture.GetPixels32();
            float z = (pixels[0].b / 255f) * 2f - 1f;
            Assert.That(
                z,
                Is.GreaterThan(0.9f),
                "Z should be recalculated to ~1.0 for flat normal"
            );
        }

        [Test]
        public void PrepareForCompression_FromDXTnm_FlatNormal_ProducesCorrectOutput()
        {
            // DXT5 (DXTnm) flat normal in AG layout
            var texture = NormalMapTestTextureFactory.CreateFlatAG(8);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(
                texture,
                TextureFormat.DXT5,
                TextureFormat.BC5,
                sourceLayout: NormalMapPreprocessor.SourceLayout.AG
            );

            var pixels = texture.GetPixels32();
            float x = (pixels[0].r / 255f) * 2f - 1f;
            float y = (pixels[0].g / 255f) * 2f - 1f;
            float z = (pixels[0].b / 255f) * 2f - 1f;
            Assert.That(Mathf.Abs(x), Is.LessThan(0.05f), "X should be ~0");
            Assert.That(Mathf.Abs(y), Is.LessThan(0.05f), "Y should be ~0");
            Assert.That(z, Is.GreaterThan(0.9f), "Z should be ~1");
        }

        [Test]
        public void PrepareForCompression_UnnormalizedInput_BecomesNormalized()
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            _createdObjects.Add(texture);
            var pixels = new Color[4];

            // With x and y both 0.8, XY lies outside the unit circle, so no Z can make the
            // vector unit length.
            float unnormalizedX = 0.8f;
            float unnormalizedY = 0.8f;
            float encodedR = unnormalizedX * 0.5f + 0.5f;
            float encodedG = unnormalizedY * 0.5f + 0.5f;

            for (int i = 0; i < 4; i++)
            {
                pixels[i] = new Color(encodedR, encodedG, 0f, 1f);
            }
            texture.SetPixels(pixels);
            texture.Apply();

            _preprocessor.PrepareForCompression(texture, TextureFormat.BC5, TextureFormat.BC5);

            var newPixels = texture.GetPixels();

            float x = newPixels[0].r * 2f - 1f;
            float y = newPixels[0].g * 2f - 1f;
            float zSquared = 1f - x * x - y * y;
            float z = zSquared > 0f ? Mathf.Sqrt(zSquared) : 0f;
            float length = Mathf.Sqrt(x * x + y * y + z * z);

            Assert.That(length, Is.EqualTo(1f).Within(0.01f), "Output normal should be normalized");
        }

        #endregion

        #region PrepareForCompression - Z Reconstruction Accuracy

        [Test]
        public void PrepareForCompression_FlatNormal_SetsCorrectZ()
        {
            var texture = NormalMapTestTextureFactory.CreateFlat(8);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(texture, TextureFormat.RGBA32, TextureFormat.BC5);

            var pixels = texture.GetPixels32();
            Assert.That(pixels[0].b, Is.GreaterThan((byte)245), "Z=1 should encode to ~255");
        }

        [Test]
        public void PrepareForCompression_TiltedNormal_CalculatesCorrectZ()
        {
            // Create a tilted normal: X=0.5, Y=0 encoded as R=191, G=128, B=~219
            byte encodedX = (byte)Mathf.Clamp((0.5f * 0.5f + 0.5f) * 255f, 0f, 255f); // 191
            byte encodedY = (byte)Mathf.Clamp((0f * 0.5f + 0.5f) * 255f, 0f, 255f); // 128
            byte encodedZ = (byte)
                Mathf.Clamp((Mathf.Sqrt(1f - 0.25f) * 0.5f + 0.5f) * 255f, 0f, 255f);
            var texture = CreateSinglePixelTexture(encodedX, encodedY, encodedZ, 255);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(texture, TextureFormat.RGBA32, TextureFormat.BC5);

            var pixels = texture.GetPixels32();
            float x = (pixels[0].r / 255f) * 2f - 1f;
            float y = (pixels[0].g / 255f) * 2f - 1f;
            float z = (pixels[0].b / 255f) * 2f - 1f;

            float expectedZ = Mathf.Sqrt(1f - x * x - y * y);
            Assert.That(
                Mathf.Abs(z - expectedZ),
                Is.LessThan(0.05f),
                $"Z={z} should match recalculated Z={expectedZ}"
            );
        }

        #endregion

        #region PrepareForCompression - Source Layout Override

        [Test]
        public void PrepareForCompression_SourceLayoutRG_ReadsFromRG()
        {
            // Positive X and Y sit in R and G. Alpha is 255, so reading X from alpha would put XY
            // outside the unit circle and reset the pixel to a flat normal.
            var texture = CreateSinglePixelTexture(192, 192, 0, 255);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(
                texture,
                TextureFormat.BC7,
                TextureFormat.BC5,
                sourceLayout: NormalMapPreprocessor.SourceLayout.RG
            );

            var pixels = texture.GetPixels32();
            Assert.That(pixels[0].r, Is.GreaterThan((byte)128));
            Assert.That(pixels[0].g, Is.GreaterThan((byte)128));
        }

        [Test]
        public void PrepareForCompression_SourceLayoutAG_ReadsFromAG()
        {
            // Positive X and Y sit in alpha and green. Red is 255, so reading X from red would put
            // XY outside the unit circle and reset the pixel to a flat normal.
            var texture = CreateSinglePixelTexture(255, 192, 255, 192);
            _createdObjects.Add(texture);

            _preprocessor.PrepareForCompression(
                texture,
                TextureFormat.BC7,
                TextureFormat.BC5,
                sourceLayout: NormalMapPreprocessor.SourceLayout.AG
            );

            var pixels = texture.GetPixels32();
            Assert.That(pixels[0].r, Is.GreaterThan((byte)128));
            Assert.That(pixels[0].g, Is.GreaterThan((byte)128));
        }

        #endregion

        #region ShouldPreserveSemanticAlpha

        [Test]
        public void ShouldPreserveSemanticAlpha_BC7_RGB_WithAlpha_ReturnsTrue()
        {
            var result = NormalMapPreprocessor.ShouldPreserveSemanticAlpha(
                TextureFormat.BC7,
                NormalMapPreprocessor.SourceLayout.RGB,
                hasSignificantAlpha: true
            );
            Assert.IsTrue(result);
        }

        [Test]
        public void ShouldPreserveSemanticAlpha_BC7_RGB_NoAlpha_ReturnsTrue()
        {
            // An RGB source stores a signed Z, and only the RGB output layout keeps it, so this
            // returns true even when alpha is not significant.
            var result = NormalMapPreprocessor.ShouldPreserveSemanticAlpha(
                TextureFormat.BC7,
                NormalMapPreprocessor.SourceLayout.RGB,
                hasSignificantAlpha: false
            );
            Assert.IsTrue(result);
        }

        [Test]
        public void ShouldPreserveSemanticAlpha_BC7_AG_WithAlpha_ReturnsFalse()
        {
            // An AG source stores the normal's X in alpha, so its alpha has no meaning of its own.
            var result = NormalMapPreprocessor.ShouldPreserveSemanticAlpha(
                TextureFormat.BC7,
                NormalMapPreprocessor.SourceLayout.AG,
                hasSignificantAlpha: true
            );
            Assert.IsFalse(result);
        }

        [Test]
        public void ShouldPreserveSemanticAlpha_BC7_RG_WithAlpha_ReturnsTrue()
        {
            var result = NormalMapPreprocessor.ShouldPreserveSemanticAlpha(
                TextureFormat.BC7,
                NormalMapPreprocessor.SourceLayout.RG,
                hasSignificantAlpha: true
            );
            Assert.IsTrue(result);
        }

        [Test]
        public void ShouldPreserveSemanticAlpha_BC7_RG_NoAlpha_ReturnsFalse()
        {
            var result = NormalMapPreprocessor.ShouldPreserveSemanticAlpha(
                TextureFormat.BC7,
                NormalMapPreprocessor.SourceLayout.RG,
                hasSignificantAlpha: false
            );
            Assert.IsFalse(result);
        }

        [Test]
        public void ShouldPreserveSemanticAlpha_DXT5_Any_ReturnsFalse()
        {
            var result = NormalMapPreprocessor.ShouldPreserveSemanticAlpha(
                TextureFormat.DXT5,
                NormalMapPreprocessor.SourceLayout.RGB,
                hasSignificantAlpha: true
            );
            Assert.IsFalse(result);
        }

        [Test]
        public void ShouldPreserveSemanticAlpha_BC5_Any_ReturnsFalse()
        {
            var result = NormalMapPreprocessor.ShouldPreserveSemanticAlpha(
                TextureFormat.BC5,
                NormalMapPreprocessor.SourceLayout.RGB,
                hasSignificantAlpha: true
            );
            Assert.IsFalse(result);
        }

        #endregion

        #region Helper Methods

        private Texture2D CreateSinglePixelTexture(byte r, byte g, byte b, byte a)
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false, true);
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(r, g, b, a);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        #endregion
    }
}
