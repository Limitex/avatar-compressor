using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    /// <summary>
    /// Turns a raw complexity score into a divisor and a target resolution. The build and the
    /// inspector preview both go through this helper so they arrive at the same result.
    /// </summary>
    internal static class AnalysisResultHelper
    {
        public static TextureAnalysisResult BuildResult(
            float score,
            int sourceWidth,
            int sourceHeight,
            bool isEmission,
            bool isNormalMap,
            ComplexityCalculator complexityCalc,
            TextureProcessor processor
        )
        {
            float clamped = Mathf.Clamp01(score);
            if (isEmission && !isNormalMap)
            {
                clamped = Mathf.Clamp01(clamped / AnalysisConstants.EmissionScoreBoostDivisor);
            }
            int divisor = complexityCalc.CalculateRecommendedDivisor(clamped);
            Vector2Int resolution = processor.CalculateNewDimensions(
                sourceWidth,
                sourceHeight,
                divisor
            );

            return new TextureAnalysisResult(clamped, divisor, resolution);
        }
    }
}
