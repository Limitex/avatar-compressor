using dev.limitex.avatar.compressor;
using dev.limitex.avatar.compressor.editor.texture;
using NUnit.Framework;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class TextureFormatSelectorTests
    {
        #region PredictFormat Desktop Tests

        [Test]
        public void PredictFormat_Desktop_NormalMap_ReturnsBC5()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Desktop,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: true,
                complexity: 0.5f,
                hasAlpha: false
            );

            Assert.AreEqual(TextureFormat.BC5, format);
        }

        [Test]
        public void PredictFormat_Desktop_NormalMapWithAlpha_ReturnsBC7()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Desktop,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: true,
                complexity: 0.5f,
                hasAlpha: true
            );

            Assert.AreEqual(TextureFormat.BC7, format);
        }

        [Test]
        public void PredictFormat_Desktop_HighComplexity_ReturnsBC7()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Desktop,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.8f,
                hasAlpha: false
            );

            Assert.AreEqual(TextureFormat.BC7, format);
        }

        [Test]
        public void PredictFormat_Desktop_WithAlpha_ReturnsDXT5()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Desktop,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.3f,
                hasAlpha: true
            );

            Assert.AreEqual(TextureFormat.DXT5, format);
        }

        [Test]
        public void PredictFormat_Desktop_Opaque_ReturnsDXT1()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Desktop,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.3f,
                hasAlpha: false
            );

            Assert.AreEqual(TextureFormat.DXT1, format);
        }

        [Test]
        public void PredictFormat_Desktop_HighQualityDisabled_DoesNotUseBC7()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Desktop,
                useHighQualityFormatForHighComplexity: false,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.9f,
                hasAlpha: false
            );

            Assert.AreEqual(TextureFormat.DXT1, format);
        }

        [Test]
        public void PredictFormat_Desktop_HighComplexityWithAlpha_ReturnsBC7()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Desktop,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.9f,
                hasAlpha: true
            );

            Assert.AreEqual(TextureFormat.BC7, format);
        }

        #endregion

        #region PredictFormat Mobile Tests

        [Test]
        public void PredictFormat_Mobile_NormalMap_ReturnsASTC4x4()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Mobile,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: true,
                complexity: 0.5f,
                hasAlpha: false
            );

            Assert.AreEqual(TextureFormat.ASTC_4x4, format);
        }

        [Test]
        public void PredictFormat_Mobile_HighComplexityWithAlpha_ReturnsASTC4x4()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Mobile,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.8f,
                hasAlpha: true
            );

            Assert.AreEqual(TextureFormat.ASTC_4x4, format);
        }

        [Test]
        public void PredictFormat_Mobile_LowComplexityWithAlpha_ReturnsASTC6x6()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Mobile,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.3f,
                hasAlpha: true
            );

            Assert.AreEqual(TextureFormat.ASTC_6x6, format);
        }

        [Test]
        public void PredictFormat_Mobile_HighComplexityOpaque_ReturnsASTC4x4()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Mobile,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.8f,
                hasAlpha: false
            );

            Assert.AreEqual(TextureFormat.ASTC_4x4, format);
        }

        [Test]
        public void PredictFormat_Mobile_MediumComplexityOpaque_ReturnsASTC6x6()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Mobile,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            // 0.5 lies between the medium cutoff, which is the threshold times
            // MediumComplexityRatio, and the threshold itself.
            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.5f,
                hasAlpha: false
            );

            Assert.AreEqual(TextureFormat.ASTC_6x6, format);
        }

        [Test]
        public void PredictFormat_Mobile_LowComplexityOpaque_ReturnsASTC8x8()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Mobile,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            // 0.2 is below the medium cutoff, which is the threshold times MediumComplexityRatio.
            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.2f,
                hasAlpha: false
            );

            Assert.AreEqual(TextureFormat.ASTC_8x8, format);
        }

        [Test]
        public void PredictFormat_Mobile_HighQualityDisabledHighComplexity_ReturnsASTC6x6()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Mobile,
                useHighQualityFormatForHighComplexity: false,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.9f,
                hasAlpha: false
            );

            // Without the high quality option, the best opaque format is the medium one.
            Assert.AreEqual(TextureFormat.ASTC_6x6, format);
        }

        #endregion

        #region PredictFormat Threshold Tests

        [Test]
        public void PredictFormat_Desktop_ExactlyAtThreshold_ReturnsBC7()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Desktop,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.7f,
                hasAlpha: false
            );

            Assert.AreEqual(TextureFormat.BC7, format);
        }

        [Test]
        public void PredictFormat_Desktop_JustBelowThreshold_ReturnsDXT1()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Desktop,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.7f
            );

            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.69f,
                hasAlpha: false
            );

            Assert.AreEqual(TextureFormat.DXT1, format);
        }

        [Test]
        public void PredictFormat_LoweredThreshold_ReturnsBC7AtThatComplexity()
        {
            var selector = new TextureFormatSelector(
                CompressionPlatform.Desktop,
                useHighQualityFormatForHighComplexity: true,
                highQualityComplexityThreshold: 0.5f
            );

            var format = selector.PredictFormat(
                isNormalMap: false,
                complexity: 0.5f,
                hasAlpha: false
            );

            Assert.AreEqual(TextureFormat.BC7, format);
        }

        [Test]
        public void PredictFormat_Mobile_LoweredThreshold_LowersMediumComplexityCutoff()
        {
            var loweredSelector = new TextureFormatSelector(
                CompressionPlatform.Mobile,
                useHighQualityFormatForHighComplexity: false,
                highQualityComplexityThreshold: 0.5f
            );
            var defaultSelector = new TextureFormatSelector(
                CompressionPlatform.Mobile,
                useHighQualityFormatForHighComplexity: false,
                highQualityComplexityThreshold: 0.7f
            );
            // The medium cutoff is the threshold times MediumComplexityRatio, so this value sits
            // above the cutoff for 0.5 and below the cutoff for 0.7.
            float complexity = 0.6f * AnalysisConstants.MediumComplexityRatio;

            var loweredFormat = loweredSelector.PredictFormat(
                isNormalMap: false,
                complexity: complexity,
                hasAlpha: false
            );
            var defaultFormat = defaultSelector.PredictFormat(
                isNormalMap: false,
                complexity: complexity,
                hasAlpha: false
            );

            Assert.AreEqual(TextureFormat.ASTC_6x6, loweredFormat);
            Assert.AreEqual(TextureFormat.ASTC_8x8, defaultFormat);
        }

        #endregion

        #region IsCompressed Tests

        [Test]
        public void IsCompressed_DXT1_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.DXT1));
        }

        [Test]
        public void IsCompressed_DXT5_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.DXT5));
        }

        [Test]
        public void IsCompressed_DXT1Crunched_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.DXT1Crunched));
        }

        [Test]
        public void IsCompressed_DXT5Crunched_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.DXT5Crunched));
        }

        [Test]
        public void IsCompressed_BC4_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.BC4));
        }

        [Test]
        public void IsCompressed_BC5_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.BC5));
        }

        [Test]
        public void IsCompressed_BC6H_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.BC6H));
        }

        [Test]
        public void IsCompressed_BC7_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.BC7));
        }

        [Test]
        public void IsCompressed_ASTC4x4_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ASTC_4x4));
        }

        [Test]
        public void IsCompressed_ASTC6x6_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ASTC_6x6));
        }

        [Test]
        public void IsCompressed_ASTC8x8_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ASTC_8x8));
        }

        [Test]
        public void IsCompressed_ETC_RGB4_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ETC_RGB4));
        }

        [Test]
        public void IsCompressed_ETC_RGB4Crunched_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ETC_RGB4Crunched));
        }

        [Test]
        public void IsCompressed_ETC2_RGB_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ETC2_RGB));
        }

        [Test]
        public void IsCompressed_ETC2_RGBA1_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ETC2_RGBA1));
        }

        [Test]
        public void IsCompressed_ETC2_RGBA8_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ETC2_RGBA8));
        }

        [Test]
        public void IsCompressed_EAC_R_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.EAC_R));
        }

        [Test]
        public void IsCompressed_EAC_RG_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.EAC_RG));
        }

        [Test]
        public void IsCompressed_EAC_R_SIGNED_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.EAC_R_SIGNED));
        }

        [Test]
        public void IsCompressed_EAC_RG_SIGNED_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.EAC_RG_SIGNED));
        }

        [Test]
        public void IsCompressed_ASTC5x5_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ASTC_5x5));
        }

        [Test]
        public void IsCompressed_ASTC10x10_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ASTC_10x10));
        }

        [Test]
        public void IsCompressed_ASTC12x12_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ASTC_12x12));
        }

        [Test]
        public void IsCompressed_ASTC_HDR_4x4_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ASTC_HDR_4x4));
        }

        [Test]
        public void IsCompressed_ASTC_HDR_5x5_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ASTC_HDR_5x5));
        }

        [Test]
        public void IsCompressed_ASTC_HDR_6x6_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ASTC_HDR_6x6));
        }

        [Test]
        public void IsCompressed_ASTC_HDR_8x8_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ASTC_HDR_8x8));
        }

        [Test]
        public void IsCompressed_ASTC_HDR_10x10_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ASTC_HDR_10x10));
        }

        [Test]
        public void IsCompressed_ASTC_HDR_12x12_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ASTC_HDR_12x12));
        }

        [Test]
        public void IsCompressed_ETC2_RGBA8Crunched_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.ETC2_RGBA8Crunched));
        }

        [Test]
        public void IsCompressed_PVRTC_RGB2_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.PVRTC_RGB2));
        }

        [Test]
        public void IsCompressed_PVRTC_RGB4_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.PVRTC_RGB4));
        }

        [Test]
        public void IsCompressed_PVRTC_RGBA2_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.PVRTC_RGBA2));
        }

        [Test]
        public void IsCompressed_PVRTC_RGBA4_ReturnsTrue()
        {
            Assert.IsTrue(TextureFormatInfo.IsCompressed(TextureFormat.PVRTC_RGBA4));
        }

        [Test]
        public void IsCompressed_RGBA32_ReturnsFalse()
        {
            Assert.IsFalse(TextureFormatInfo.IsCompressed(TextureFormat.RGBA32));
        }

        [Test]
        public void IsCompressed_RGB24_ReturnsFalse()
        {
            Assert.IsFalse(TextureFormatInfo.IsCompressed(TextureFormat.RGB24));
        }

        [Test]
        public void IsCompressed_ARGB32_ReturnsFalse()
        {
            Assert.IsFalse(TextureFormatInfo.IsCompressed(TextureFormat.ARGB32));
        }

        #endregion

        #region HasSignificantAlpha Tests

        [Test]
        public void HasSignificantAlpha_FullyOpaque_ReturnsFalse()
        {
            var texture = CreateOpaqueTexture(64, 64);

            var result = TextureFormatSelector.HasSignificantAlpha(texture);

            Assert.IsFalse(result);

            Object.DestroyImmediate(texture);
        }

        [Test]
        public void HasSignificantAlpha_WithTransparentPixels_ReturnsTrue()
        {
            var texture = CreateTextureWithAlpha(64, 64);

            var result = TextureFormatSelector.HasSignificantAlpha(texture);

            Assert.IsTrue(result);

            Object.DestroyImmediate(texture);
        }

        [Test]
        public void HasSignificantAlpha_MostlyOpaque_ReturnsFalse()
        {
            var texture = CreateMostlyOpaqueTexture(64, 64);

            var result = TextureFormatSelector.HasSignificantAlpha(texture);

            Assert.IsFalse(result);

            Object.DestroyImmediate(texture);
        }

        [Test]
        public void HasSignificantAlpha_SemiTransparent_ReturnsTrue()
        {
            var texture = CreateSemiTransparentTexture(64, 64);

            var result = TextureFormatSelector.HasSignificantAlpha(texture);

            Assert.IsTrue(result);

            Object.DestroyImmediate(texture);
        }

        #endregion

        #region ConvertFrozenFormat Tests

        [Test]
        public void ConvertFrozenFormat_DXT1_ReturnsDXT1()
        {
            var result = TextureFormatSelector.ConvertFrozenFormat(FrozenTextureFormat.DXT1);

            Assert.AreEqual(TextureFormat.DXT1, result);
        }

        [Test]
        public void ConvertFrozenFormat_DXT5_ReturnsDXT5()
        {
            var result = TextureFormatSelector.ConvertFrozenFormat(FrozenTextureFormat.DXT5);

            Assert.AreEqual(TextureFormat.DXT5, result);
        }

        [Test]
        public void ConvertFrozenFormat_BC5_ReturnsBC5()
        {
            var result = TextureFormatSelector.ConvertFrozenFormat(FrozenTextureFormat.BC5);

            Assert.AreEqual(TextureFormat.BC5, result);
        }

        [Test]
        public void ConvertFrozenFormat_BC7_ReturnsBC7()
        {
            var result = TextureFormatSelector.ConvertFrozenFormat(FrozenTextureFormat.BC7);

            Assert.AreEqual(TextureFormat.BC7, result);
        }

        [Test]
        public void ConvertFrozenFormat_ASTC4x4_ReturnsASTC4x4()
        {
            var result = TextureFormatSelector.ConvertFrozenFormat(FrozenTextureFormat.ASTC_4x4);

            Assert.AreEqual(TextureFormat.ASTC_4x4, result);
        }

        [Test]
        public void ConvertFrozenFormat_ASTC6x6_ReturnsASTC6x6()
        {
            var result = TextureFormatSelector.ConvertFrozenFormat(FrozenTextureFormat.ASTC_6x6);

            Assert.AreEqual(TextureFormat.ASTC_6x6, result);
        }

        [Test]
        public void ConvertFrozenFormat_ASTC8x8_ReturnsASTC8x8()
        {
            var result = TextureFormatSelector.ConvertFrozenFormat(FrozenTextureFormat.ASTC_8x8);

            Assert.AreEqual(TextureFormat.ASTC_8x8, result);
        }

        [Test]
        public void ConvertFrozenFormat_Auto_ThrowsArgumentException()
        {
            Assert.Throws<System.ArgumentException>(() =>
            {
                TextureFormatSelector.ConvertFrozenFormat(FrozenTextureFormat.Auto);
            });
        }

        #endregion

        #region ResolvePlatform Tests

        [Test]
        public void ResolvePlatform_Desktop_ReturnsDesktop()
        {
            var result = TextureFormatSelector.ResolvePlatform(CompressionPlatform.Desktop);

            Assert.AreEqual(CompressionPlatform.Desktop, result);
        }

        [Test]
        public void ResolvePlatform_Mobile_ReturnsMobile()
        {
            var result = TextureFormatSelector.ResolvePlatform(CompressionPlatform.Mobile);

            Assert.AreEqual(CompressionPlatform.Mobile, result);
        }

        [Test]
        public void ResolvePlatform_Auto_ReturnsNonAuto()
        {
            var result = TextureFormatSelector.ResolvePlatform(CompressionPlatform.Auto);

            Assert.That(
                result,
                Is.EqualTo(CompressionPlatform.Desktop).Or.EqualTo(CompressionPlatform.Mobile)
            );
        }

        #endregion

        #region Helper Methods

        private static Texture2D CreateOpaqueTexture(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(128, 128, 128, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static Texture2D CreateTextureWithAlpha(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];

            for (int i = 0; i < pixels.Length; i++)
            {
                byte alpha = (byte)(i % 2 == 0 ? 128 : 255);
                pixels[i] = new Color32(128, 128, 128, alpha);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static Texture2D CreateMostlyOpaqueTexture(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];

            byte opaqueAlpha = (byte)(AnalysisConstants.SignificantAlphaThreshold + 2);
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(128, 128, 128, opaqueAlpha);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static Texture2D CreateSemiTransparentTexture(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];

            byte transparentAlpha = (byte)(AnalysisConstants.SignificantAlphaThreshold - 50);
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(128, 128, 128, transparentAlpha);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        #endregion
    }
}
