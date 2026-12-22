using dev.limitex.avatar.compressor.editor;

namespace dev.limitex.avatar.compressor.editor.texture
{
    internal readonly struct TextureComplexityResult : IAnalysisResult
    {
        /// <summary>
        /// The score lies between 0 and 1. A higher score means the texture has more detail and
        /// needs more resolution.
        /// </summary>
        public float Score { get; }

        public TextureComplexityResult(float score)
        {
            Score = score;
        }
    }
}
