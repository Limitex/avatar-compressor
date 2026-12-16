using dev.limitex.avatar.compressor.editor;
using UnityEngine;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal readonly struct TextureAnalysisResult : IAnalysisResult
    {
        /// <summary>
        /// The analyzed complexity, between 0 and 1.
        /// </summary>
        public float NormalizedComplexity { get; }

        public int RecommendedDivisor { get; }

        public Vector2Int RecommendedResolution { get; }

        public float Score => NormalizedComplexity;

        public TextureAnalysisResult(float complexity, int divisor, Vector2Int resolution)
        {
            NormalizedComplexity = complexity;
            RecommendedDivisor = divisor;
            RecommendedResolution = resolution;
        }
    }
}
