using dev.limitex.avatar.compressor.editor.texture.ui;
using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    [CustomEditor(typeof(TextureCompressor))]
    internal sealed class TextureCompressorEditor : CompressorEditorBase
    {
        // These sections keep their own search and UI state.
        private FrozenTexturesSection _frozenSection;
        private PreviewSection _previewSection;

        // Foldout state for the static sections, which keep no state themselves.
        private bool _showExclusionsSection;
        private bool _showTextureFiltersSection;
        private bool _showLilToonOptimizationsSection = true;

        protected override void OnEnable()
        {
            base.OnEnable();
            _frozenSection = new FrozenTexturesSection();
            _previewSection = new PreviewSection();
        }

        protected override void DrawInspectorContent()
        {
            var config = (TextureCompressor)target;

            EditorGUILayout.Space(5);

            PresetSection.Draw(config);
            EditorGUILayout.Space(10);

            SettingsSection.Draw(config, serializedObject, ref _showAdvancedSettings);
            EditorGUILayout.Space(10);

            FilterSection.DrawTextureFilters(config, ref _showTextureFiltersSection);
            EditorGUILayout.Space(10);

            FilterSection.DrawLilToonOptimizations(config, ref _showLilToonOptimizationsSection);
            EditorGUILayout.Space(10);

            FilterSection.DrawExclusions(config, ref _showExclusionsSection);
            EditorGUILayout.Space(15);

            _frozenSection.Draw(config);
            EditorGUILayout.Space(15);

            _previewSection.Draw(config);
        }
    }
}
