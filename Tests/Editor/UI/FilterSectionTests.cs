using dev.limitex.avatar.compressor;
using NUnit.Framework;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class FilterSectionTests
    {
        private GameObject _testObject;
        private TextureCompressor _config;

        [SetUp]
        public void SetUp()
        {
            _testObject = new GameObject("TestAvatar");
            _config = _testObject.AddComponent<TextureCompressor>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_testObject != null)
            {
                Object.DestroyImmediate(_testObject);
            }
        }

        #region Texture Filter Tests

        [Test]
        public void NewConfig_AllFiltersEnabled()
        {
            Assert.That(_config.ProcessMainTextures, Is.True);
            Assert.That(_config.ProcessNormalMaps, Is.True);
            Assert.That(_config.ProcessEmissionMaps, Is.True);
            Assert.That(_config.ProcessOtherTextures, Is.True);
        }

        #endregion

        #region Excluded Paths Tests

        [Test]
        public void NewConfig_ExcludedPathsIsEmpty()
        {
            // The Add Path menu offers presets, but a new component starts with none applied.
            Assert.That(_config.ExcludedPaths, Is.Not.Null);
            Assert.That(_config.ExcludedPaths, Is.Empty);
        }

        #endregion

        #region ExcludedPathPresets Tests

        [Test]
        public void ExcludedPathPresets_HasPresets()
        {
            Assert.That(ExcludedPathPresets.Presets, Is.Not.Null);
            Assert.That(ExcludedPathPresets.Presets.Length, Is.GreaterThan(0));
        }

        [Test]
        public void ExcludedPathPresets_AllPresetsHaveLabel()
        {
            foreach (var preset in ExcludedPathPresets.Presets)
            {
                Assert.That(
                    preset.Label,
                    Is.Not.Null.And.Not.Empty,
                    "All presets should have a label"
                );
            }
        }

        [Test]
        public void ExcludedPathPresets_AllPresetsHavePath()
        {
            foreach (var preset in ExcludedPathPresets.Presets)
            {
                Assert.That(
                    preset.Path,
                    Is.Not.Null.And.Not.Empty,
                    $"Preset '{preset.Label}' should have a path"
                );
            }
        }

        [Test]
        public void ExcludedPathPresets_PathsStartWithAssetsOrPackages()
        {
            foreach (var preset in ExcludedPathPresets.Presets)
            {
                Assert.That(
                    preset.Path.StartsWith("Assets/") || preset.Path.StartsWith("Packages/"),
                    Is.True,
                    $"Preset path '{preset.Path}' should start with Assets/ or Packages/"
                );
            }
        }

        #endregion

        #region Preset Behavior Tests

        [Test]
        public void ApplyPreset_DoesNotChangeTextureFilters()
        {
            // Texture filters are per-component settings that presets leave as they are.
            _config.ProcessMainTextures = false;
            _config.ProcessNormalMaps = false;
            _config.ProcessEmissionMaps = false;
            _config.ProcessOtherTextures = false;

            _config.ApplyPreset(CompressorPreset.Balanced);

            Assert.That(_config.ProcessMainTextures, Is.False);
            Assert.That(_config.ProcessNormalMaps, Is.False);
            Assert.That(_config.ProcessEmissionMaps, Is.False);
            Assert.That(_config.ProcessOtherTextures, Is.False);
        }

        [Test]
        public void ApplyPreset_Custom_DoesNotChangeTextureFilters()
        {
            _config.ProcessMainTextures = false;
            _config.ProcessNormalMaps = false;
            _config.ProcessEmissionMaps = false;
            _config.ProcessOtherTextures = false;

            _config.ApplyPreset(CompressorPreset.Custom);

            Assert.That(_config.ProcessMainTextures, Is.False);
            Assert.That(_config.ProcessNormalMaps, Is.False);
            Assert.That(_config.ProcessEmissionMaps, Is.False);
            Assert.That(_config.ProcessOtherTextures, Is.False);
        }

        [Test]
        public void ApplyPreset_DoesNotChangeExcludedPaths()
        {
            _config.ExcludedPaths.Clear();
            _config.ExcludedPaths.Add("Assets/Test/");

            _config.ApplyPreset(CompressorPreset.Aggressive);

            Assert.That(_config.ExcludedPaths.Count, Is.EqualTo(1));
            Assert.That(_config.ExcludedPaths[0], Is.EqualTo("Assets/Test/"));
        }

        #endregion
    }
}
