using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.ui
{
    internal static class ThumbnailControl
    {
        /// <summary>
        /// Clicking the thumbnail pings the texture in the Project window.
        /// </summary>
        /// <param name="texture">May be null, which draws a blank thumbnail.</param>
        public static void DrawClickable(Texture2D texture, float size = 40f)
        {
            // Enable the GUI so the thumbnail stays clickable inside a disabled group.
            var wasEnabled = GUI.enabled;
            GUI.enabled = true;

            var preview = texture != null ? AssetPreview.GetAssetPreview(texture) : null;
            var thumbnailContent = new GUIContent(
                preview ?? Texture2D.whiteTexture,
                AvatarCompressorLocalization.Tr("Common:label:thumbnailHighlight:tooltip")
            );
            var thumbnailStyle = new GUIStyle(GUI.skin.label)
            {
                padding = new RectOffset(0, 0, 0, 0),
            };

            if (
                GUILayout.Button(
                    thumbnailContent,
                    thumbnailStyle,
                    GUILayout.Width(size),
                    GUILayout.Height(size)
                )
            )
            {
                if (texture != null)
                {
                    EditorGUIUtility.PingObject(texture);
                }
            }

            if (texture != null)
            {
                EditorGUIUtility.AddCursorRect(GUILayoutUtility.GetLastRect(), MouseCursor.Link);
            }

            GUI.enabled = wasEnabled;
        }
    }
}
