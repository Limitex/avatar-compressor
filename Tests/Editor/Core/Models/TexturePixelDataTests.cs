using dev.limitex.avatar.compressor.editor.texture;
using NUnit.Framework;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class ProcessedPixelDataTests
    {
        #region Default Value Tests

        [Test]
        public void ProcessedPixelData_DefaultValues_OpaquePixelsNull()
        {
            var data = default(ProcessedPixelData);

            Assert.That(data.OpaquePixels, Is.Null);
        }

        [Test]
        public void ProcessedPixelData_DefaultValues_GrayscaleNull()
        {
            var data = default(ProcessedPixelData);

            Assert.That(data.Grayscale, Is.Null);
        }

        [Test]
        public void ProcessedPixelData_DefaultValues_DimensionsZero()
        {
            var data = default(ProcessedPixelData);

            Assert.That(data.Width, Is.EqualTo(0));
            Assert.That(data.Height, Is.EqualTo(0));
        }

        [Test]
        public void ProcessedPixelData_DefaultValues_OpaqueCountZero()
        {
            var data = default(ProcessedPixelData);

            Assert.That(data.OpaqueCount, Is.EqualTo(0));
        }

        [Test]
        public void ProcessedPixelData_DefaultValues_FlagsAreFalse()
        {
            var data = default(ProcessedPixelData);

            Assert.That(data.IsNormalMap, Is.False);
        }

        #endregion

        #region Complete Initialization Tests

        [Test]
        public void ProcessedPixelData_CompleteInitialization_AllFieldsSet()
        {
            var opaquePixels = new Color[64 * 64];
            var grayscale = new float[64 * 64];

            for (int i = 0; i < opaquePixels.Length; i++)
            {
                opaquePixels[i] = Color.gray;
                grayscale[i] = 0.5f;
            }

            var data = new ProcessedPixelData
            {
                OpaquePixels = opaquePixels,
                Grayscale = grayscale,
                Width = 64,
                Height = 64,
                OpaqueCount = 64 * 64,
                IsNormalMap = false,
            };

            Assert.That(data.OpaquePixels.Length, Is.EqualTo(64 * 64));
            Assert.That(data.Grayscale.Length, Is.EqualTo(64 * 64));
            Assert.That(data.Width, Is.EqualTo(64));
            Assert.That(data.Height, Is.EqualTo(64));
            Assert.That(data.OpaqueCount, Is.EqualTo(64 * 64));
            Assert.That(data.IsNormalMap, Is.False);
        }

        #endregion
    }
}
