namespace TorrentPipeline.Core.Pipeline.Matchers;

using TorrentPipeline.Core.Pipeline.Matchers.Base;

/// <summary>
/// Matches filenames in the format:
///   [Provider] Series Name - S04E04
/// </summary>
internal class SxxEyyMatcher : Matcher
{
    protected override string Pattern()
    {
        return $"[%provider%] %series% - %season:sxx%%episode:eyy%";
    }
}


