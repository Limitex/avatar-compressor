using dev.limitex.avatar.compressor.editor.texture;
using NUnit.Framework;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class TextureAnalysisResultTests
    {
        #region Constructor Tests

        [Test]
        public void Constructor_SetsNormalizedComplexity()
        {
            var result = new TextureAnalysisResult(0.5f, 2, new Vector2Int(512, 512));

            Assert.That(result.NormalizedComplexity, Is.EqualTo(0.5f));
        }

        [Test]
        public void Constructor_SetsRecommendedDivisor()
        {
            var result = new TextureAnalysisResult(0.5f, 4, new Vector2Int(256, 256));

            Assert.That(result.RecommendedDivisor, Is.EqualTo(4));
        }

        [Test]
        public void Constructor_SetsRecommendedResolution()
        {
            var resolution = new Vector2Int(512, 256);
            var result = new TextureAnalysisResult(0.5f, 2, resolution);

            Assert.That(result.RecommendedResolution, Is.EqualTo(resolution));
        }

        #endregion

        #region IAnalysisResult Implementation Tests

        [Test]
        public void Score_ReturnsNormalizedComplexity()
        {
            var result = new TextureAnalysisResult(0.75f, 2, new Vector2Int(512, 512));

            Assert.That(result.Score, Is.EqualTo(result.NormalizedComplexity));
        }

        #endregion

        #region Struct Behavior Tests

        [Test]
        public void Struct_DefaultValue_HasZeroValues()
        {
            var result = default(TextureAnalysisResult);

            Assert.That(result.NormalizedComplexity, Is.EqualTo(0f));
            Assert.That(result.RecommendedDivisor, Is.EqualTo(0));
            Assert.That(result.RecommendedResolution, Is.EqualTo(Vector2Int.zero));
        }

        #endregion
    }
}
