using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture.ui
{
    internal static class PresetScanner
    {
        private static List<CustomTextureCompressorPreset> _cachedPresets;
        private static double _cacheTime;
        private const double CacheValiditySeconds = 2.0;

        /// <summary>
        /// Returns the presets that have a non-empty MenuPath. The asset search is cached for
        /// <see cref="CacheValiditySeconds"/>, and every call returns its own copy of the list.
        /// </summary>
        public static List<CustomTextureCompressorPreset> GetMenuPresets()
        {
            double currentTime = EditorApplication.timeSinceStartup;

            if (_cachedPresets != null && (currentTime - _cacheTime) < CacheValiditySeconds)
            {
                return new List<CustomTextureCompressorPreset>(_cachedPresets);
            }

            var presets = new List<CustomTextureCompressorPreset>();

            string[] guids = AssetDatabase.FindAssets("t:CustomTextureCompressorPreset");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var preset = AssetDatabase.LoadAssetAtPath<CustomTextureCompressorPreset>(path);

                if (preset != null && !string.IsNullOrEmpty(preset.MenuPath))
                {
                    presets.Add(preset);
                }
            }

            presets.Sort(
                (a, b) =>
                {
                    int orderCompare = a.MenuOrder.CompareTo(b.MenuOrder);
                    if (orderCompare != 0)
                        return orderCompare;
                    return string.Compare(a.MenuPath, b.MenuPath, StringComparison.Ordinal);
                }
            );

            _cachedPresets = presets;
            _cacheTime = currentTime;

            return new List<CustomTextureCompressorPreset>(presets);
        }

        public static GenericMenu BuildPresetMenu(
            CustomTextureCompressorPreset currentPreset,
            Action<CustomTextureCompressorPreset> onPresetSelected
        )
        {
            var menu = new GenericMenu();

            var presets = GetMenuPresets();

            if (presets.Count > 0)
            {
                AddPresetsToMenu(menu, presets, currentPreset, onPresetSelected);
            }
            else
            {
                menu.AddDisabledItem(
                    new GUIContent(AvatarCompressorLocalization.Tr("TextureCompressor:menu:none"))
                );
            }

            return menu;
        }

        private static void AddPresetsToMenu(
            GenericMenu menu,
            List<CustomTextureCompressorPreset> presets,
            CustomTextureCompressorPreset currentPreset,
            Action<CustomTextureCompressorPreset> onPresetSelected
        )
        {
            foreach (var preset in presets)
            {
                var presetRef = preset;
                bool isSelected = currentPreset != null && currentPreset == preset;

                var restriction = PresetLocationResolver.GetRestriction(preset);
                string suffix = restriction switch
                {
                    PresetRestriction.BuiltIn => AvatarCompressorLocalization.Tr(
                        "TextureCompressor:menu:builtInSuffix"
                    ),
                    PresetRestriction.ExternalPackage => AvatarCompressorLocalization.Tr(
                        "TextureCompressor:menu:packageSuffix"
                    ),
                    _ => "",
                };

                menu.AddItem(
                    new GUIContent(preset.MenuPath + suffix),
                    isSelected,
                    () => onPresetSelected?.Invoke(presetRef)
                );
            }
        }
    }
}
