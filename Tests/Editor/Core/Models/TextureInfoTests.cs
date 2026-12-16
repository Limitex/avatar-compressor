using dev.limitex.avatar.compressor.editor.texture;
using NUnit.Framework;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class TextureInfoTests
    {
        #region Default Values Tests

        [Test]
        public void TextureInfo_DefaultValues_IsProcessedTrue()
        {
            var info = new TextureInfo();

            Assert.That(info.IsProcessed, Is.True);
        }

        [Test]
        public void TextureInfo_DefaultValues_SkipReasonNone()
        {
            var info = new TextureInfo();

            Assert.That(info.SkipReason, Is.EqualTo(SkipReason.None));
        }

        [Test]
        public void TextureInfo_DefaultValues_ReferencesNotNull()
        {
            var info = new TextureInfo();

            Assert.That(info.References, Is.Not.Null);
            Assert.That(info.References.Count, Is.EqualTo(0));
        }

        [Test]
        public void TextureInfo_DefaultValues_TextureTypeIsDefault()
        {
            var info = new TextureInfo();

            Assert.That(info.TextureType, Is.EqualTo(default(TexturePropertyCategory)));
        }

        [Test]
        public void TextureInfo_DefaultValues_FlagsAreFalse()
        {
            var info = new TextureInfo();

            Assert.That(info.IsNormalMap, Is.False);
            Assert.That(info.IsEmission, Is.False);
        }

        #endregion

        #region References Collection Tests

        [Test]
        public void TextureInfo_AddReference_IncreasesCount()
        {
            var info = new TextureInfo();
            var reference = new MaterialTextureReference();

            info.References.Add(reference);

            Assert.That(info.References.Count, Is.EqualTo(1));
        }

        [Test]
        public void TextureInfo_References_AreSharedAcrossAccesses()
        {
            var info = new TextureInfo();
            var refs1 = info.References;
            var refs2 = info.References;

            Assert.That(refs1, Is.SameAs(refs2));
        }

        #endregion
    }

    [TestFixture]
    internal class MaterialTextureReferenceTests
    {
        #region Default Values Tests

        [Test]
        public void MaterialTextureReference_DefaultValues_AllNull()
        {
            var reference = new MaterialTextureReference();

            Assert.That(reference.Material, Is.Null);
            Assert.That(reference.PropertyName, Is.Null);
            Assert.That(reference.Renderer, Is.Null);
        }

        #endregion
    }

    [TestFixture]
    internal class SkipReasonTests
    {
        [Test]
        public void SkipReason_None_HasValueZero()
        {
            Assert.That((int)SkipReason.None, Is.EqualTo(0));
        }

        [Test]
        public void SkipReason_AllValues_AreDistinct()
        {
            var values = new[]
            {
                SkipReason.None,
                SkipReason.TooSmall,
                SkipReason.FilteredByType,
                SkipReason.FrozenSkip,
                SkipReason.RuntimeGenerated,
                SkipReason.ExcludedPath,
                SkipReason.ExcludedTexture,
            };

            var uniqueValues = new System.Collections.Generic.HashSet<SkipReason>(values);

            Assert.That(uniqueValues.Count, Is.EqualTo(values.Length));
        }
    }
}
