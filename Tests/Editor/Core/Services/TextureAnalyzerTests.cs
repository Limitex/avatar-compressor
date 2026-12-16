using System.Collections.Generic;
using dev.limitex.avatar.compressor;
using dev.limitex.avatar.compressor.editor.texture;
using NUnit.Framework;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class TextureAnalyzerTests
    {
        private TextureProcessor _processor;

        [SetUp]
        public void SetUp()
        {
            _processor = new TextureProcessor(32, 2048, true, ResizeBackendPreference.CPU);
        }

        #region Strategy Configuration Tests

        [TestCase(AnalysisStrategyType.Fast, 1f, 0f, 0f)]
        [TestCase(AnalysisStrategyType.HighAccuracy, 0f, 1f, 0f)]
        [TestCase(AnalysisStrategyType.Perceptual, 0f, 0f, 1f)]
        [TestCase(AnalysisStrategyType.Combined, 1f, 1f, 1f)]
        [TestCase(AnalysisStrategyType.Combined, 0f, 0f, 0f)]
        public void AnalyzeBatch_WithStrategyAndWeights_ScoresNoiseAboveUniform(
            AnalysisStrategyType strategy,
            float fastWeight,
            float highAccuracyWeight,
            float perceptualWeight
        )
        {
            var analyzer = new TextureAnalyzer(
                strategy,
                fastWeight,
                highAccuracyWeight,
                perceptualWeight,
                _processor,
                AnalysisBackendPreference.CPU
            );
            var noise = CreateNoiseTexture(64, 64, 42);
            var uniform = CreateUniformTexture(64, 64, Color.gray);
            var textures = new Dictionary<Texture2D, TextureInfo>
            {
                {
                    noise,
                    new TextureInfo { IsNormalMap = false, IsEmission = false }
                },
                {
                    uniform,
                    new TextureInfo { IsNormalMap = false, IsEmission = false }
                },
            };

            var result = analyzer.AnalyzeBatch(textures);

            Assert.That(result[noise], Is.GreaterThan(result[uniform]));

            Object.DestroyImmediate(noise);
            Object.DestroyImmediate(uniform);
        }

        #endregion

        #region AnalyzeBatch Tests

        [Test]
        public void AnalyzeBatch_EmptyDictionary_ReturnsEmptyResult()
        {
            var analyzer = new TextureAnalyzer(AnalysisStrategyType.Fast, 1f, 0f, 0f, _processor);

            var textures = new Dictionary<Texture2D, TextureInfo>();
            var result = analyzer.AnalyzeBatch(textures);

            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void AnalyzeBatch_SingleTexture_ReturnsOneResult()
        {
            var analyzer = new TextureAnalyzer(AnalysisStrategyType.Fast, 1f, 0f, 0f, _processor);

            var texture = CreateTestTexture(64, 64);
            var textures = new Dictionary<Texture2D, TextureInfo>
            {
                {
                    texture,
                    new TextureInfo { IsNormalMap = false, IsEmission = false }
                },
            };

            var result = analyzer.AnalyzeBatch(textures);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));

            Object.DestroyImmediate(texture);
        }

        [Test]
        public void AnalyzeBatch_MultipleTextures_ReturnsAllResults()
        {
            var analyzer = new TextureAnalyzer(AnalysisStrategyType.Fast, 1f, 0f, 0f, _processor);

            var texture1 = CreateTestTexture(64, 64);
            var texture2 = CreateTestTexture(128, 128);
            var texture3 = CreateTestTexture(256, 256);

            var textures = new Dictionary<Texture2D, TextureInfo>
            {
                {
                    texture1,
                    new TextureInfo { IsNormalMap = false, IsEmission = false }
                },
                {
                    texture2,
                    new TextureInfo { IsNormalMap = false, IsEmission = false }
                },
                {
                    texture3,
                    new TextureInfo { IsNormalMap = false, IsEmission = false }
                },
            };

            var result = analyzer.AnalyzeBatch(textures);

            Assert.AreEqual(3, result.Count);
            Assert.IsTrue(result.ContainsKey(texture1));
            Assert.IsTrue(result.ContainsKey(texture2));
            Assert.IsTrue(result.ContainsKey(texture3));

            Object.DestroyImmediate(texture1);
            Object.DestroyImmediate(texture2);
            Object.DestroyImmediate(texture3);
        }

        [Test]
        public void AnalyzeBatch_FlatNormalMap_ReturnsLowComplexity()
        {
            var analyzer = new TextureAnalyzer(AnalysisStrategyType.Fast, 1f, 0f, 0f, _processor);

            var texture = CreateFlatNormalMapTexture(64, 64);
            var textures = new Dictionary<Texture2D, TextureInfo>
            {
                {
                    texture,
                    new TextureInfo { IsNormalMap = true, IsEmission = false }
                },
            };

            var result = analyzer.AnalyzeBatch(textures);

            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.ContainsKey(texture));
            Assert.That(result[texture], Is.LessThan(0.5f));

            Object.DestroyImmediate(texture);
        }

        [Test]
        public void AnalyzeBatch_EmissionTexture_SameRawScoreAsNonEmission()
        {
            var analyzer = new TextureAnalyzer(AnalysisStrategyType.Fast, 1f, 0f, 0f, _processor);

            var textureNormal = CreateTestTexture(64, 64);
            var textureEmission = CreateTestTexture(64, 64);

            var texturesNormal = new Dictionary<Texture2D, TextureInfo>
            {
                {
                    textureNormal,
                    new TextureInfo { IsNormalMap = false, IsEmission = false }
                },
            };
            var texturesEmission = new Dictionary<Texture2D, TextureInfo>
            {
                {
                    textureEmission,
                    new TextureInfo { IsNormalMap = false, IsEmission = true }
                },
            };

            var resultNormal = analyzer.AnalyzeBatch(texturesNormal);
            var resultEmission = analyzer.AnalyzeBatch(texturesEmission);

            // The backend returns raw scores. The service layer applies the emission boost later.
            Assert.That(
                resultEmission[textureEmission],
                Is.EqualTo(resultNormal[textureNormal]).Within(0.001f)
            );

            Object.DestroyImmediate(textureNormal);
            Object.DestroyImmediate(textureEmission);
        }

        [Test]
        public void AnalyzeBatch_MixedTextureTypes_ScoresMatchSingleTextureBatches()
        {
            var analyzer = new TextureAnalyzer(AnalysisStrategyType.Fast, 1f, 0f, 0f, _processor);

            var mainTex = CreateTestTexture(64, 64);
            var normalTex = CreateFlatNormalMapTexture(64, 64);
            var emissionTex = CreateTestTexture(64, 64);

            var textures = new Dictionary<Texture2D, TextureInfo>
            {
                {
                    mainTex,
                    new TextureInfo { IsNormalMap = false, IsEmission = false }
                },
                {
                    normalTex,
                    new TextureInfo { IsNormalMap = true, IsEmission = false }
                },
                {
                    emissionTex,
                    new TextureInfo { IsNormalMap = false, IsEmission = true }
                },
            };

            var result = analyzer.AnalyzeBatch(textures);
            var mainAlone = analyzer.AnalyzeBatch(
                new Dictionary<Texture2D, TextureInfo>
                {
                    {
                        mainTex,
                        new TextureInfo { IsNormalMap = false, IsEmission = false }
                    },
                }
            );
            var normalAlone = analyzer.AnalyzeBatch(
                new Dictionary<Texture2D, TextureInfo>
                {
                    {
                        normalTex,
                        new TextureInfo { IsNormalMap = true, IsEmission = false }
                    },
                }
            );

            Assert.AreEqual(3, result.Count);
            Assert.That(result[mainTex], Is.EqualTo(mainAlone[mainTex]).Within(0.001f));
            Assert.That(result[normalTex], Is.EqualTo(normalAlone[normalTex]).Within(0.001f));
            // mainTex and emissionTex have the same pixels, and the raw score ignores IsEmission.
            Assert.That(result[emissionTex], Is.EqualTo(result[mainTex]).Within(0.001f));

            Object.DestroyImmediate(mainTex);
            Object.DestroyImmediate(normalTex);
            Object.DestroyImmediate(emissionTex);
        }

        #endregion

        #region Result Validation Tests

        [Test]
        public void AnalyzeBatch_Result_HasValidComplexity()
        {
            var analyzer = new TextureAnalyzer(AnalysisStrategyType.Fast, 1f, 0f, 0f, _processor);

            var texture = CreateNoiseTexture(64, 64, 42);
            var textures = new Dictionary<Texture2D, TextureInfo>
            {
                {
                    texture,
                    new TextureInfo { IsNormalMap = false, IsEmission = false }
                },
            };

            var result = analyzer.AnalyzeBatch(textures);

            Assert.That(result[texture], Is.InRange(0f, 1f));

            Object.DestroyImmediate(texture);
        }

        [Test]
        public void AnalyzeBatch_UniformTexture_ReturnsLowComplexity()
        {
            var analyzer = new TextureAnalyzer(AnalysisStrategyType.Fast, 1f, 0f, 0f, _processor);

            var texture = CreateUniformTexture(64, 64, Color.gray);
            var textures = new Dictionary<Texture2D, TextureInfo>
            {
                {
                    texture,
                    new TextureInfo { IsNormalMap = false, IsEmission = false }
                },
            };

            var result = analyzer.AnalyzeBatch(textures);

            Assert.That(result[texture], Is.LessThan(0.3f));

            Object.DestroyImmediate(texture);
        }

        [Test]
        public void AnalyzeBatch_NoiseTexture_ReturnsHigherComplexity()
        {
            var analyzer = new TextureAnalyzer(AnalysisStrategyType.Fast, 1f, 0f, 0f, _processor);

            var texture = CreateNoiseTexture(64, 64, 42);
            var textures = new Dictionary<Texture2D, TextureInfo>
            {
                {
                    texture,
                    new TextureInfo { IsNormalMap = false, IsEmission = false }
                },
            };

            var result = analyzer.AnalyzeBatch(textures);

            Assert.That(result[texture], Is.GreaterThan(0.1f));

            Object.DestroyImmediate(texture);
        }

        #endregion

        #region Strategy Comparison Tests

        [Test]
        public void AnalyzeBatch_DifferentStrategies_ProduceValidResults()
        {
            var analyzerFast = new TextureAnalyzer(
                AnalysisStrategyType.Fast,
                1f,
                0f,
                0f,
                _processor
            );

            var analyzerHighAccuracy = new TextureAnalyzer(
                AnalysisStrategyType.HighAccuracy,
                0f,
                1f,
                0f,
                _processor
            );

            var texture = CreateNoiseTexture(64, 64, 42);
            var textures = new Dictionary<Texture2D, TextureInfo>
            {
                {
                    texture,
                    new TextureInfo { IsNormalMap = false, IsEmission = false }
                },
            };

            var resultFast = analyzerFast.AnalyzeBatch(textures);
            var resultHighAccuracy = analyzerHighAccuracy.AnalyzeBatch(textures);

            Assert.That(resultFast[texture], Is.InRange(0f, 1f));
            Assert.That(resultHighAccuracy[texture], Is.InRange(0f, 1f));

            Object.DestroyImmediate(texture);
        }

        #endregion

        #region Helper Methods

        private static Texture2D CreateTestTexture(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            System.Random random = new System.Random(123);

            for (int i = 0; i < pixels.Length; i++)
            {
                float v = (float)random.NextDouble();
                pixels[i] = new Color(v, v, v, 1f);
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private static Texture2D CreateUniformTexture(int width, int height, Color color)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private static Texture2D CreateNoiseTexture(int width, int height, int seed)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            System.Random random = new System.Random(seed);

            for (int i = 0; i < pixels.Length; i++)
            {
                float r = (float)random.NextDouble();
                float g = (float)random.NextDouble();
                float b = (float)random.NextDouble();
                pixels[i] = new Color(r, g, b, 1f);
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private static Texture2D CreateFlatNormalMapTexture(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];

            // A flat normal (0, 0, 1) is stored as the color (0.5, 0.5, 1.0).
            Color flatNormal = new Color(0.5f, 0.5f, 1f, 1f);

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = flatNormal;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        #endregion
    }
}
