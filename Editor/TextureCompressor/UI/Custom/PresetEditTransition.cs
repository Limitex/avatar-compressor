using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture.ui
{
    internal static class PresetEditTransition
    {
        /// <summary>
        /// Leaves edit mode when the preset can no longer be edited directly, for example after it
        /// was locked. The preset's settings are applied again, so unsaved edits are lost. Call it
        /// before drawing the custom preset UI.
        /// </summary>
        public static void EnsureValidEditState(TextureCompressor config)
        {
            if (config == null)
                return;

            if (
                !PresetEditorState.IsCustomEditable(config)
                && PresetEditorState.IsInEditMode(config)
            )
            {
                if (config.CustomPresetAsset != null)
                {
                    config.CustomPresetAsset.ApplyTo(config);
                    EditorUtility.SetDirty(config);
                }
                PresetEditorState.SetEditMode(config, false);
            }
        }

        /// <summary>
        /// When the preset has to be unlinked before editing, the user is asked to confirm first.
        /// After an unlink, the current GUI pass ends through <see cref="GUIUtility.ExitGUI"/>.
        /// </summary>
        public static void TryEnterEditMode(TextureCompressor config)
        {
            if (config == null)
                return;

            var restriction = PresetEditorState.GetRestriction(config);

            if (restriction.CanDirectEdit())
            {
                PresetEditorState.SwitchToEditMode(config);
                InternalEditorUtility.RepaintAllViews();
                return;
            }

            string title = AvatarCompressorLocalization.Tr(
                "TextureCompressor:dialog:unlinkPresetTitle"
            );
            string reason = restriction switch
            {
                PresetRestriction.BuiltIn => AvatarCompressorLocalization.Tr(
                    "TextureCompressor:dialog:unlinkPresetReasonBuiltIn"
                ),
                PresetRestriction.ExternalPackage => AvatarCompressorLocalization.Tr(
                    "TextureCompressor:dialog:unlinkPresetReasonPackage"
                ),
                _ => AvatarCompressorLocalization.Tr(
                    "TextureCompressor:dialog:unlinkPresetReasonLocked"
                ),
            };
            string message = AvatarCompressorLocalization.Tr(
                "TextureCompressor:dialog:unlinkPresetMessage",
                reason
            );

            bool confirmed = EditorUtility.DisplayDialog(
                title,
                message,
                AvatarCompressorLocalization.Tr("TextureCompressor:dialog:unlinkPresetConfirm"),
                AvatarCompressorLocalization.Tr("Common:label:cancel")
            );

            if (!confirmed)
                return;

            Undo.RecordObject(config, "Unlink Preset and Edit");
            PresetEditorState.UnlinkPresetAndSwitchToEditMode(config);
            EditorUtility.SetDirty(config);
            GUIUtility.ExitGUI();
        }
    }
}
