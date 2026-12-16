namespace dev.limitex.avatar.compressor.editor
{
    internal interface IAnalyzer<in TInput, out TResult>
        where TResult : IAnalysisResult
    {
        TResult Analyze(TInput input);
    }
}
