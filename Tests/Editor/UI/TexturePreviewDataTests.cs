using dev.limitex.avatar.compressor;
using dev.limitex.avatar.compressor.editor.texture;
using dev.limitex.avatar.compressor.editor.texture.ui;
using NUnit.Framework;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class TexturePreviewDataTests
    {
        #region Default Value Tests

        [Test]
        public void TexturePreviewData_DefaultValues_TextureNull()
        {
            var data = new TexturePreviewData();

            Assert.That(data.Texture, Is.Null);
        }

        [Test]
        public void TexturePreviewData_DefaultValues_GuidNull()
        {
            var data = new TexturePreviewData();

            Assert.That(data.Guid, Is.Null);
        }

        [Test]
        public void TexturePreviewData_DefaultValues_ComplexityZero()
        {
            var data = new TexturePreviewData();

            Assert.That(data.Complexity, Is.EqualTo(0f));
        }

        [Test]
        public void TexturePreviewData_DefaultValues_RecommendedDivisorZero()
        {
            var data = new TexturePreviewData();

            Assert.That(data.RecommendedDivisor, Is.EqualTo(0));
        }

        [Test]
        public void TexturePreviewData_DefaultValues_SizesZero()
        {
            var data = new TexturePreviewData();

            Assert.That(data.OriginalSize, Is.EqualTo(Vector2Int.zero));
            Assert.That(data.RecommendedSize, Is.EqualTo(Vector2Int.zero));
        }

        [Test]
        public void TexturePreviewData_DefaultValues_MemoryZero()
        {
            var data = new TexturePreviewData();

            Assert.That(data.OriginalMemory, Is.EqualTo(0));
            Assert.That(data.EstimatedMemory, Is.EqualTo(0));
        }

        [Test]
        public void TexturePreviewData_DefaultValues_FlagsAreFalse()
        {
            var data = new TexturePreviewData();

            Assert.That(data.IsProcessed, Is.False);
            Assert.That(data.IsNormalMap, Is.False);
            Assert.That(data.HasAlpha, Is.False);
            Assert.That(data.IsFrozen, Is.False);
        }

        [Test]
        public void TexturePreviewData_DefaultValues_SkipReasonNone()
        {
            var data = new TexturePreviewData();

            Assert.That(data.SkipReason, Is.EqualTo(SkipReason.None));
        }

        [Test]
        public void TexturePreviewData_DefaultValues_PredictedFormatNull()
        {
            var data = new TexturePreviewData();

            Assert.That(data.PredictedFormat, Is.Null);
        }

        [Test]
        public void TexturePreviewData_DefaultValues_FrozenSettingsNull()
        {
            var data = new TexturePreviewData();

            Assert.That(data.FrozenSettings, Is.Null);
        }

        #endregion
    }
}
