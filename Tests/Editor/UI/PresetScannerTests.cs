using System.Collections.Generic;
using System.Reflection;
using dev.limitex.avatar.compressor;
using dev.limitex.avatar.compressor.editor.texture.ui;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.tests
{
    [TestFixture]
    internal class PresetScannerTests
    {
        private const string TestAssetFolder = "Assets/_LAC_TMP_PresetScanner";

        private CustomTextureCompressorPreset _presetWithMenuPath;
        private List<string> _createdAssetPaths;

        [SetUp]
        public void SetUp()
        {
            _presetWithMenuPath = ScriptableObject.CreateInstance<CustomTextureCompressorPreset>();
            _presetWithMenuPath.MenuPath = "Test/Preset";
            _createdAssetPaths = new List<string>();

            if (!AssetDatabase.IsValidFolder(TestAssetFolder))
            {
                AssetDatabase.CreateFolder("Assets", "_LAC_TMP_PresetScanner");
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (_presetWithMenuPath != null)
            {
                Object.DestroyImmediate(_presetWithMenuPath);
            }

            foreach (var path in _createdAssetPaths)
            {
                AssetDatabase.DeleteAsset(path);
            }
            _createdAssetPaths.Clear();

            if (AssetDatabase.IsValidFolder(TestAssetFolder))
            {
                AssetDatabase.DeleteAsset(TestAssetFolder);
            }

            // The cached list would still hold the deleted presets for later tests.
            ClearScannerCache();
        }

        #region GetMenuPresets Tests

        [Test]
        public void GetMenuPresets_SavedPresets_ReturnsOnlyThoseWithMenuPath()
        {
            var withPath = CreatePresetAsset("WithPath", "LACTest/WithPath", 100);
            var withoutPath = CreatePresetAsset("WithoutPath", "", 100);
            ClearScannerCache();

            var presets = PresetScanner.GetMenuPresets();

            CollectionAssert.Contains(presets, withPath);
            CollectionAssert.DoesNotContain(presets, withoutPath);
        }

        #endregion

        #region BuildPresetMenu Tests

        [Test]
        public void BuildPresetMenu_AddsOneItemPerMenuPreset()
        {
            CreatePresetAsset("MenuItem", "LACTest/MenuItem", 100);
            ClearScannerCache();
            int presetCount = PresetScanner.GetMenuPresets().Count;

            var menu = PresetScanner.BuildPresetMenu(
                currentPreset: null,
                onPresetSelected: _ => { }
            );

            Assert.That(menu.GetItemCount(), Is.EqualTo(presetCount));
        }

        [Test]
        public void BuildPresetMenu_WithNullCallback_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                var menu = PresetScanner.BuildPresetMenu(
                    currentPreset: null,
                    onPresetSelected: null
                );
            });
        }

        [Test]
        public void BuildPresetMenu_WithCurrentPreset_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                PresetScanner.BuildPresetMenu(
                    currentPreset: _presetWithMenuPath,
                    onPresetSelected: _ => { }
                );
            });
        }

        #endregion

        #region Cache Tests

        [Test]
        public void GetMenuPresets_ReturnsCopyOfList()
        {
            var list1 = PresetScanner.GetMenuPresets();
            var list2 = PresetScanner.GetMenuPresets();

            Assert.That(list1, Is.Not.SameAs(list2));
        }

        #endregion

        #region Sorting Tests

        [Test]
        public void GetMenuPresets_DifferentMenuOrder_SortsByMenuOrderBeforeMenuPath()
        {
            var laterOrder = CreatePresetAsset("OrderA", "LACTest/A", 200);
            var earlierOrderZ = CreatePresetAsset("OrderZ", "LACTest/Z", 100);
            var earlierOrderB = CreatePresetAsset("OrderB", "LACTest/B", 100);
            ClearScannerCache();

            var presets = PresetScanner.GetMenuPresets();

            Assert.That(
                OnlyThese(presets, laterOrder, earlierOrderZ, earlierOrderB),
                Is.EqualTo(new[] { earlierOrderB, earlierOrderZ, laterOrder })
            );
        }

        [Test]
        public void GetMenuPresets_SameMenuOrder_SortsByMenuPath()
        {
            var zebra = CreatePresetAsset("Zebra", "LACTest/Zebra", 100);
            var apple = CreatePresetAsset("Apple", "LACTest/Apple", 100);
            var mango = CreatePresetAsset("Mango", "LACTest/Mango", 100);
            ClearScannerCache();

            var presets = PresetScanner.GetMenuPresets();

            Assert.That(
                OnlyThese(presets, zebra, apple, mango),
                Is.EqualTo(new[] { apple, mango, zebra })
            );
        }

        [Test]
        public void GetMenuPresets_PresetWithDefaultMenuOrder_SortsAfterBuiltInPresets()
        {
            var userPreset = ScriptableObject.CreateInstance<CustomTextureCompressorPreset>();
            userPreset.MenuPath = "LACTest/User";
            SavePresetAsset(userPreset, "User");
            ClearScannerCache();

            var presets = PresetScanner.GetMenuPresets();

            int userIndex = presets.IndexOf(userPreset);
            Assert.That(userIndex, Is.GreaterThanOrEqualTo(0));
            var builtInPresets = presets.FindAll(p =>
                PresetLocationResolver.GetRestriction(p) == PresetRestriction.BuiltIn
            );
            Assert.That(
                builtInPresets,
                Is.Not.Empty,
                "The package's built-in presets should be found by the asset search."
            );
            foreach (var builtIn in builtInPresets)
            {
                Assert.That(
                    presets.IndexOf(builtIn),
                    Is.LessThan(userIndex),
                    $"Built-in preset '{builtIn.MenuPath}' should be listed before a new preset."
                );
            }
        }

        #endregion

        #region Helpers

        private CustomTextureCompressorPreset CreatePresetAsset(
            string fileName,
            string menuPath,
            int menuOrder
        )
        {
            var preset = ScriptableObject.CreateInstance<CustomTextureCompressorPreset>();
            preset.MenuPath = menuPath;
            preset.MenuOrder = menuOrder;
            SavePresetAsset(preset, fileName);
            return preset;
        }

        private void SavePresetAsset(CustomTextureCompressorPreset preset, string fileName)
        {
            string path = $"{TestAssetFolder}/{fileName}.asset";
            AssetDatabase.CreateAsset(preset, path);
            _createdAssetPaths.Add(path);
        }

        // GetMenuPresets caches its asset search for a few seconds, so a test that has just saved
        // presets has to drop the cache to see them.
        private static void ClearScannerCache()
        {
            var field = typeof(PresetScanner).GetField(
                "_cachedPresets",
                BindingFlags.Static | BindingFlags.NonPublic
            );
            Assert.IsNotNull(field, "PresetScanner should have a static _cachedPresets field.");
            field.SetValue(null, null);
        }

        private static List<CustomTextureCompressorPreset> OnlyThese(
            List<CustomTextureCompressorPreset> presets,
            params CustomTextureCompressorPreset[] wanted
        )
        {
            var wantedSet = new HashSet<CustomTextureCompressorPreset>(wanted);
            return presets.FindAll(wantedSet.Contains);
        }

        #endregion
    }
}
