using dev.limitex.avatar.compressor.editor.texture.ui;
using NUnit.Framework;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class PresetColorsTests
    {
        #region Color Definition Tests

        [Test]
        public void HighQuality_IsGreenish()
        {
            Assert.That(PresetColors.HighQuality.g, Is.GreaterThan(PresetColors.HighQuality.r));
        }

        [Test]
        public void Quality_IsGreenish()
        {
            Assert.That(PresetColors.Quality.g, Is.GreaterThan(PresetColors.Quality.r));
        }

        [Test]
        public void Balanced_IsBluish()
        {
            Assert.That(PresetColors.Balanced.b, Is.GreaterThan(PresetColors.Balanced.r));
        }

        [Test]
        public void Aggressive_IsYellowOrange()
        {
            Assert.That(PresetColors.Aggressive.r, Is.GreaterThan(0.5f));
            Assert.That(PresetColors.Aggressive.g, Is.GreaterThan(0.5f));
        }

        [Test]
        public void Maximum_IsReddish()
        {
            Assert.That(PresetColors.Maximum.r, Is.GreaterThan(PresetColors.Maximum.g));
            Assert.That(PresetColors.Maximum.r, Is.GreaterThan(PresetColors.Maximum.b));
        }

        [Test]
        public void Custom_IsPurplish()
        {
            Assert.That(PresetColors.Custom.r, Is.GreaterThan(0.5f));
            Assert.That(PresetColors.Custom.b, Is.GreaterThan(0.5f));
        }

        #endregion

        #region Color Validity Tests

        [Test]
        public void AllColors_HaveValidRGBRange()
        {
            var colors = new[]
            {
                PresetColors.HighQuality,
                PresetColors.Quality,
                PresetColors.Balanced,
                PresetColors.Aggressive,
                PresetColors.Maximum,
                PresetColors.Custom,
            };

            foreach (var color in colors)
            {
                Assert.That(color.r, Is.InRange(0f, 1f), "Red component should be in [0, 1]");
                Assert.That(color.g, Is.InRange(0f, 1f), "Green component should be in [0, 1]");
                Assert.That(color.b, Is.InRange(0f, 1f), "Blue component should be in [0, 1]");
            }
        }

        [Test]
        public void AllColors_AreDistinct()
        {
            var colors = new[]
            {
                PresetColors.HighQuality,
                PresetColors.Quality,
                PresetColors.Balanced,
                PresetColors.Aggressive,
                PresetColors.Maximum,
                PresetColors.Custom,
            };

            for (int i = 0; i < colors.Length; i++)
            {
                for (int j = i + 1; j < colors.Length; j++)
                {
                    Assert.That(
                        colors[i],
                        Is.Not.EqualTo(colors[j]),
                        $"Colors at index {i} and {j} should be distinct"
                    );
                }
            }
        }

        [Test]
        public void AllColors_HaveDefaultAlpha()
        {
            var colors = new[]
            {
                PresetColors.HighQuality,
                PresetColors.Quality,
                PresetColors.Balanced,
                PresetColors.Aggressive,
                PresetColors.Maximum,
                PresetColors.Custom,
            };

            foreach (var color in colors)
            {
                Assert.That(color.a, Is.EqualTo(1f), "Alpha should be 1.0 by default");
            }
        }

        #endregion

        #region Visual Hierarchy Tests

        [Test]
        public void ColorProgression_HighQualityToMaximum_GreenToRed()
        {
            // The colors move from green toward red as the presets give up more quality for size.
            Assert.That(
                PresetColors.HighQuality.g,
                Is.GreaterThan(PresetColors.Maximum.g),
                "High quality should be more green than Maximum"
            );
            Assert.That(
                PresetColors.Maximum.r,
                Is.GreaterThan(PresetColors.HighQuality.r),
                "Maximum should be more red than High quality"
            );
        }

        #endregion
    }
}
