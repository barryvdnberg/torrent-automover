namespace TorrentPipeline.Core.Pipeline.Matchers;

using TorrentPipeline.Core.Pipeline.Matchers.Base;

/// <summary>
/// Matches filenames in the format:
///   [Provider] Series Name S04 - 04
/// </summary>
internal class SxxMatcher : Matcher
{
    protected override string Pattern()
    {
        return $"[%provider%] %series% S%season% - %episode%";
    }
}


