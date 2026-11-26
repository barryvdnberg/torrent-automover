namespace TorrentPipeline.Core.Pipeline.Matchers;

using TorrentPipeline.Core.Pipeline.Matchers.Base;

/// <summary>
/// Matches filenames in the format:
///   [Provider] Series Name 2 - 5
///   [Provider] Series Name - 5
/// </summary>
internal class StandardMatcher : Matcher
{
    protected override string Pattern()
    {
        return "[%provider%] %series% %season:optional% - %episode%";
    }
}


