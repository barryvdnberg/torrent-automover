namespace TorrentPipeline.Core.Pipeline.Matchers;

using TorrentPipeline.Core.Pipeline.Matchers.Base;

/// <summary>
/// Matches filenames in the format:
///   Series Name S04E04
/// </summary>
internal class NoProviderMatcher : Matcher
{
    protected override string Pattern()
    {
        return $"%series% S%season%E%episode%";
    }

    protected override void OnMatch(MatchInfo matchInfo, string? baseName = null)
    {
        matchInfo.Provider = "Unknown";
    }
}


