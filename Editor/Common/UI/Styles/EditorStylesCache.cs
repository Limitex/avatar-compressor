using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.ui
{
    /// <summary>
    /// Each style is created on first use, because EditorStyles cannot be read before the
    /// editor skin has loaded.
    /// </summary>
    internal static class EditorStylesCache
    {
        private static GUIStyle _centeredLabel;
        private static GUIStyle _centeredBoldLabel;
        private static GUIStyle _clippedBoldLabel;
        private static GUIStyle _linkStyle;
        private static GUIStyle _hiddenCountStyle;
        private static GUIStyle _modifiedStatusStyle;
        private static GUIStyle _syncedStatusStyle;

        [InitializeOnLoadMethod]
        private static void ClearCacheOnDomainReload()
        {
            _centeredLabel = null;
            _centeredBoldLabel = null;
            _clippedBoldLabel = null;
            _linkStyle = null;
            _hiddenCountStyle = null;
            _modifiedStatusStyle = null;
            _syncedStatusStyle = null;
        }

        public static GUIStyle CenteredLabel =>
            _centeredLabel ??= new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
            };

        public static GUIStyle CenteredBoldLabel =>
            _centeredBoldLabel ??= new GUIStyle(EditorStyles.miniBoldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
            };

        public static GUIStyle ClippedBoldLabel =>
            _clippedBoldLabel ??= new GUIStyle(EditorStyles.boldLabel)
            {
                clipping = TextClipping.Clip,
            };

        /// <summary>
        /// The style has no link color of its own. Callers set GUI.color instead.
        /// </summary>
        public static GUIStyle LinkStyle => _linkStyle ??= new GUIStyle(EditorStyles.miniLabel);

        public static GUIStyle HiddenCountStyle =>
            _hiddenCountStyle ??= new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.6f, 0.6f, 0.6f) },
            };

        public static GUIStyle CreateButtonStyle(bool isSelected, float height = 40f)
        {
            return new GUIStyle(GUI.skin.button)
            {
                fontStyle = isSelected ? FontStyle.Bold : FontStyle.Normal,
                fixedHeight = height,
                margin = new RectOffset(0, 0, 0, 0),
            };
        }

        /// <summary>
        /// Used when the settings differ from the linked custom preset.
        /// </summary>
        public static GUIStyle ModifiedStatusStyle =>
            _modifiedStatusStyle ??= new GUIStyle(EditorStyles.miniLabel)
            {
                normal = { textColor = new Color(1f, 0.6f, 0.2f) },
            };

        /// <summary>
        /// Used when the settings match the linked custom preset.
        /// </summary>
        public static GUIStyle SyncedStatusStyle =>
            _syncedStatusStyle ??= new GUIStyle(EditorStyles.miniLabel)
            {
                normal = { textColor = new Color(0.4f, 0.8f, 0.4f) },
            };
    }
}
