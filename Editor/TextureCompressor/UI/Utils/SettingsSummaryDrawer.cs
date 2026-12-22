using dev.limitex.avatar.compressor;
using UnityEditor;

namespace dev.limitex.avatar.compressor.editor.texture.ui
{
    internal static class SettingsSummaryDrawer
    {
        public static void Draw(TextureCompressor config, string title = null)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(
                title ?? AvatarCompressorLocalization.Tr("TextureCompressor:label:currentSettings"),
                EditorStyles.boldLabel
            );

            EditorGUILayout.LabelField(
                AvatarCompressorLocalization.Tr(
                    "TextureCompressor:message:summaryStrategy",
                    TextureCompressorEnumLabels.Text(config.Strategy)
                )
            );
            EditorGUILayout.LabelField(
                AvatarCompressorLocalization.Tr(
                    "TextureCompressor:message:summaryDivisorRange",
                    config.MinDivisor,
                    config.MaxDivisor
                )
            );
            EditorGUILayout.LabelField(
                AvatarCompressorLocalization.Tr(
                    "TextureCompressor:message:summaryResolutionRange",
                    config.MinResolution,
                    config.MaxResolution
                )
            );
            EditorGUILayout.LabelField(
                AvatarCompressorLocalization.Tr(
                    "TextureCompressor:message:summaryComplexityThresholds",
                    config.LowComplexityThreshold,
                    config.HighComplexityThreshold
                )
            );

            EditorGUILayout.EndVertical();
        }
    }
}
