namespace dev.limitex.avatar.compressor.editor
{
    internal interface IAnalysisResult
    {
        /// <summary>
        /// A value between 0 and 1. What it measures depends on the analyzer.
        /// </summary>
        float Score { get; }
    }
}
