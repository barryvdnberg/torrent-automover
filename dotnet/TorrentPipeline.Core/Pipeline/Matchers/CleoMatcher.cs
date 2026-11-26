namespace TorrentPipeline.Core.Pipeline.Matchers;

using TorrentPipeline.Core.Pipeline.Matchers.Base;

/// <summary>
/// Matches filenames in the format:
///   [Provider]SeriesName_S04E04
/// </summary>
internal class CleoMatcher : Matcher
{
    protected override string Pattern()
    {
        return "[%provider%]%series% %season:sxx:optional% - %episode%";
    }
}


