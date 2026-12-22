using dev.limitex.avatar.compressor;
using UnityEditor;

namespace dev.limitex.avatar.compressor.editor.texture.ui
{
    internal static class PresetLocationResolver
    {
        private static UnityEditor.PackageManager.PackageInfo _packageInfo;

        public static PresetRestriction GetRestriction(CustomTextureCompressorPreset preset)
        {
            if (preset == null)
                return PresetRestriction.None;

            var path = AssetDatabase.GetAssetPath(preset);

            if (IsBuiltInPreset(path))
                return PresetRestriction.BuiltIn;

            if (IsInPackage(path))
                return PresetRestriction.ExternalPackage;

            if (preset.Lock)
                return PresetRestriction.Locked;

            return PresetRestriction.None;
        }

        /// <summary>
        /// Returns true if the preset asset lies inside this package, which is where the built-in
        /// presets are.
        /// </summary>
        private static bool IsBuiltInPreset(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return false;

            _packageInfo ??= UnityEditor.PackageManager.PackageInfo.FindForAssembly(
                typeof(PresetLocationResolver).Assembly
            );

            // When not installed as a package, all presets are considered user presets
            if (_packageInfo == null)
                return false;

            return assetPath.StartsWith(_packageInfo.assetPath);
        }

        private static bool IsInPackage(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return false;

            return assetPath.StartsWith("Packages/");
        }
    }
}
