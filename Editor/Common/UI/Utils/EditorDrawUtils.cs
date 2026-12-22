using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.ui
{
    internal static class EditorDrawUtils
    {
        /// <summary>
        /// Language-independent marker for unavailable values.
        /// </summary>
        public const string NotAvailableText = "N/A";

        public static void DrawSectionHeader(string label)
        {
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        }

        public static void DrawProgressBar(float value, float width, float height, Color fillColor)
        {
            Rect progressRect = EditorGUILayout.GetControlRect(
                GUILayout.Width(width),
                GUILayout.Height(height)
            );
            EditorGUI.DrawRect(progressRect, new Color(0.2f, 0.2f, 0.2f));
            Rect filledRect = new Rect(
                progressRect.x,
                progressRect.y,
                progressRect.width * value,
                progressRect.height
            );
            EditorGUI.DrawRect(filledRect, fillColor);
        }

        public static void DrawSeparator()
        {
            EditorGUILayout.Space(5);
            Rect rect = EditorGUILayout.GetControlRect(false, 1);
            EditorGUI.DrawRect(rect, new Color(0.5f, 0.5f, 0.5f, 0.5f));
            EditorGUILayout.Space(5);
        }

        public static void DrawHiddenCount(int hiddenCount)
        {
            string hiddenText = AvatarCompressorLocalization.Tr(
                "Common:message:searchHidden",
                hiddenCount
            );
            EditorGUILayout.LabelField(hiddenText, EditorStylesCache.HiddenCountStyle);
        }

        /// <param name="color">Background color, applied only while selected.</param>
        /// <param name="width">Fixed width. Zero or less makes the button fill the row.</param>
        public static bool DrawColoredButton(
            string label,
            string tooltip,
            Color color,
            bool isSelected,
            float height = 40f,
            float width = 0f
        )
        {
            var style = EditorStylesCache.CreateButtonStyle(isSelected, height);

            Color originalBg = GUI.backgroundColor;
            if (isSelected)
            {
                GUI.backgroundColor = color;
            }

            GUILayoutOption widthOption =
                width > 0f ? GUILayout.Width(width) : GUILayout.ExpandWidth(true);
            bool clicked = GUILayout.Button(new GUIContent(label, tooltip), style, widthOption);

            GUI.backgroundColor = originalBg;

            return clicked;
        }
    }
}
