using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal static class AnalysisBackendFactory
    {
        private const string ShaderPath =
            "Packages/dev.limitex.avatar-compressor/"
            + "Editor/TextureCompressor/Analysis/Shaders/TextureAnalysis.compute";

        /// <summary>
        /// Returns the GPU backend when the preference allows it, compute shaders work and
        /// the shader compiled. Otherwise, or when the GPU backend fails to initialize, it
        /// returns the CPU backend.
        /// </summary>
        public static ITextureAnalysisBackend Create(
            AnalysisStrategyType strategy,
            float fastWeight,
            float highAccuracyWeight,
            float perceptualWeight,
            TextureProcessor processor,
            AnalysisBackendPreference backendPreference = AnalysisBackendPreference.Auto
        )
        {
            if (backendPreference != AnalysisBackendPreference.CPU && IsGpuUsable(out var shader))
            {
                try
                {
                    return new GpuAnalysisBackend(
                        shader,
                        strategy,
                        fastWeight,
                        highAccuracyWeight,
                        perceptualWeight
                    );
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning(
                        $"[Texture Compressor] GPU analysis backend initialization failed, "
                            + $"falling back to CPU: {e}"
                    );
                }
            }

            return CreateCpuBackend(
                strategy,
                fastWeight,
                highAccuracyWeight,
                perceptualWeight,
                processor
            );
        }

        private static CpuAnalysisBackend CreateCpuBackend(
            AnalysisStrategyType strategy,
            float fastWeight,
            float highAccuracyWeight,
            float perceptualWeight,
            TextureProcessor processor
        )
        {
            var standardAnalyzer = AnalyzerFactory.Create(
                strategy,
                fastWeight,
                highAccuracyWeight,
                perceptualWeight
            );
            var normalMapAnalyzer = AnalyzerFactory.CreateNormalMapAnalyzer();

            return new CpuAnalysisBackend(standardAnalyzer, normalMapAnalyzer, processor);
        }

        public static bool SelectsGpu(AnalysisBackendPreference backendPreference)
        {
            return backendPreference != AnalysisBackendPreference.CPU && IsGpuUsable(out _);
        }

        /// <summary>
        /// Create and SelectsGpu share this check so the preferences UI shows the backend that
        /// Create will pick. Checking the Preprocess kernel alone is enough to catch a shader
        /// that failed to compile. If some other kernel is missing, the GpuAnalysisBackend
        /// constructor throws and Create falls back to the CPU with a warning.
        /// </summary>
        private static bool IsGpuUsable(out ComputeShader shader)
        {
            shader = null;

            if (
                !SystemInfo.supportsComputeShaders
                || !SystemInfo.supportsAsyncGPUReadback
                || ComputeShaderSupport.IsUnreliableComputeRenderer()
            )
                return false;

            return ComputeShaderSupport.TryLoadCompiledShader(ShaderPath, out shader, "Preprocess");
        }
    }
}
