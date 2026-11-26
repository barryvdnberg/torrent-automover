namespace TorrentPipeline.Core.Pipeline.Matchers;

using TorrentPipeline.Core.Pipeline.Matchers.Base;

/// <summary>
/// Matches filenames in the format:
///   [Provider] Series Name 2nd season - 5
/// </summary>
internal class OrdinalMatcher : Matcher
{
    protected override string Pattern()
    {
        return $"[%provider%] %series% %season:ordinal% - %episode%";
    }
}


