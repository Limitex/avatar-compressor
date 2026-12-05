using System.Collections.Generic;
using dev.limitex.avatar.compressor.editor.ui;
using UnityEditor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture.ui
{
    /// <summary>
    /// Texture Compressor section of the shared Avatar Compressor
    /// preferences window.
    /// </summary>
    internal sealed class TextureCompressorPreferencesSection : IPreferencesSection
    {
        public string Title => "Texture Compressor";

        public IEnumerable<string> Keywords =>
            new[] { "Texture", "Analysis", "Resize", "Backend", "GPU", "CPU" };

        // GPU availability is static per editor session (statics reset on
        // domain reload), so the GPU check is cached per preference value
        // to keep the shader-asset probes off the repaint path.
        private AnalysisBackendPreference? _analysisCheckedFor;
        private bool _analysisSelectsGpu;
        private ResizeBackendPreference? _resizeCheckedFor;
        private bool _resizeSelectsGpu;

        public void Draw()
        {
            // Change checks keep EditorPrefs writes off the repaint path.
            EditorGUI.BeginChangeCheck();
            var analysisBackend = LocalizedEnumPopup.Draw(
                AvatarCompressorLocalization.Content(
                    "TextureCompressor:prop:analysisBackend",
                    "TextureCompressor:prop:analysisBackend:tooltip"
                ),
                TextureCompressorPreferences.AnalysisBackend,
                TextureCompressorEnumLabels.Text
            );
            if (EditorGUI.EndChangeCheck())
                TextureCompressorPreferences.AnalysisBackend = analysisBackend;
            if (_analysisCheckedFor != analysisBackend)
            {
                _analysisSelectsGpu = AnalysisBackendFactory.SelectsGpu(analysisBackend);
                _analysisCheckedFor = analysisBackend;
            }
            DrawBackendInUse(analysisBackend == AnalysisBackendPreference.CPU, _analysisSelectsGpu);

            EditorGUILayout.Space(4);

            EditorGUI.BeginChangeCheck();
            var resizeBackend = LocalizedEnumPopup.Draw(
                AvatarCompressorLocalization.Content(
                    "TextureCompressor:prop:resizeBackend",
                    "TextureCompressor:prop:resizeBackend:tooltip"
                ),
                TextureCompressorPreferences.ResizeBackend,
                TextureCompressorEnumLabels.Text
            );
            if (EditorGUI.EndChangeCheck())
                TextureCompressorPreferences.ResizeBackend = resizeBackend;
            if (_resizeCheckedFor != resizeBackend)
            {
                _resizeSelectsGpu = AreaAverageResizerFactory.SelectsGpu(resizeBackend);
                _resizeCheckedFor = resizeBackend;
            }
            DrawBackendInUse(resizeBackend == ResizeBackendPreference.CPU, _resizeSelectsGpu);
        }

        private static void DrawBackendInUse(bool cpuForced, bool selectsGpu)
        {
            string backend =
                selectsGpu ? "GPU"
                : cpuForced ? "CPU"
                : AvatarCompressorLocalization.Tr(
                    "TextureCompressor:message:backendCpuGpuUnavailable"
                );
            EditorGUILayout.HelpBox(
                AvatarCompressorLocalization.Tr("TextureCompressor:message:backendInUse", backend),
                MessageType.None
            );
        }
    }
}
