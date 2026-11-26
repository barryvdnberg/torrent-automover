namespace TorrentPipeline.Core.Pipeline.Matchers;

using TorrentPipeline.Core.Pipeline.Matchers.Base;

/// <summary>
/// Matches filenames in the format:
///   [Provider] Series Name II - 5
/// </summary>
internal class RomanMatcher : Matcher
{
    protected override string Pattern()
    {
        return $"[%provider%] %series% %season:roman% - %episode%";
    }
}


