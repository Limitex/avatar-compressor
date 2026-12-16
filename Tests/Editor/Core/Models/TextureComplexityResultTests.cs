using dev.limitex.avatar.compressor.editor.texture;
using NUnit.Framework;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class TextureComplexityResultTests
    {
        #region Constructor Tests

        [Test]
        public void Constructor_SetsScore()
        {
            var result = new TextureComplexityResult(0.5f);

            Assert.That(result.Score, Is.EqualTo(0.5f));
        }

        #endregion

        #region Struct Behavior Tests

        [Test]
        public void Struct_DefaultValue_HasZeroScore()
        {
            var result = default(TextureComplexityResult);

            Assert.That(result.Score, Is.EqualTo(0f));
        }

        #endregion
    }
}
