using dev.limitex.avatar.compressor.editor.ui;
using nadena.dev.ndmf.runtime;
using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor
{
    /// <summary>
    /// Shared inspector layout for the compressor components. Subclasses draw their own
    /// settings in DrawInspectorContent, which runs between the avatar root warning and
    /// the GitHub link.
    /// </summary>
    internal abstract class CompressorEditorBase : Editor
    {
        protected bool _showAdvancedSettings;

        protected virtual void OnEnable()
        {
            AvatarCompressorLocalization.Changed += Repaint;
        }

        protected virtual void OnDisable()
        {
            AvatarCompressorLocalization.Changed -= Repaint;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            if (AvatarCompressorPreferences.ShowLanguagePickerInInspector)
            {
                AvatarCompressorLocalization.DrawLanguagePicker();
                EditorGUILayout.Space(8);
            }

            DrawAvatarRootWarningIfNeeded();

            DrawInspectorContent();

            EditorGUILayout.Space(15);
            GitHubSection.Draw();

            serializedObject.ApplyModifiedProperties();
        }

        protected abstract void DrawInspectorContent();

        private void DrawAvatarRootWarningIfNeeded()
        {
            var component = target as Component;
            if (component == null)
                return;

            if (!RuntimeUtil.IsAvatarRoot(component.transform))
            {
                EditorGUILayout.HelpBox(
                    AvatarCompressorLocalization.Tr("Common:message:avatarRootWarning"),
                    MessageType.Warning
                );
                EditorGUILayout.Space(5);
            }
        }
    }
}
