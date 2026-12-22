using UnityEditor;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal enum AnalysisBackendPreference
    {
        /// <summary>Use GPU if available, otherwise fall back to CPU.</summary>
        Auto,

        CPU,
    }

    internal enum ResizeBackendPreference
    {
        /// <summary>Use GPU if available, otherwise fall back to CPU.</summary>
        Auto,

        CPU,
    }

    /// <summary>
    /// Texture Compressor editor preferences, shown as a section of the
    /// shared Avatar Compressor preferences window.
    /// </summary>
    internal static class TextureCompressorPreferences
    {
        private const string AnalysisBackendKey =
            AvatarCompressorPreferences.PrefsPrefix + "analysisBackend";
        private const string ResizeBackendKey =
            AvatarCompressorPreferences.PrefsPrefix + "resizeBackend";

        public static AnalysisBackendPreference AnalysisBackend
        {
            get =>
                (AnalysisBackendPreference)
                    EditorPrefs.GetInt(AnalysisBackendKey, (int)AnalysisBackendPreference.Auto);
            set => EditorPrefs.SetInt(AnalysisBackendKey, (int)value);
        }

        public static ResizeBackendPreference ResizeBackend
        {
            get =>
                (ResizeBackendPreference)
                    EditorPrefs.GetInt(ResizeBackendKey, (int)ResizeBackendPreference.Auto);
            set => EditorPrefs.SetInt(ResizeBackendKey, (int)value);
        }
    }
}
