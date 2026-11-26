namespace TorrentPipeline.Core.Pipeline.Matchers;

using TorrentPipeline.Core.Pipeline.Matchers.Base;
using System.Text.RegularExpressions;

/// <summary>
/// Matches filenames in the format:
///   S04E04-Episode Name
/// The series match will actually be the episode name because Ember does not include the series name in the filename.
/// </summary>
internal partial class EmberMatcher : Matcher
{
    protected override string Pattern()
    {
        return "%season:sxx%%episode:eyy%-%series%";
    }

    protected override void OnMatch(MatchInfo matchInfo, string? baseName = null)
    {
        if (baseName is null)
        {
            throw new Exception("Base name is not provided for EmberMatcher. Cannot extract series name and season number.");
        }

        
        if (baseName.EndsWith(".mkv") || baseName.EndsWith(".mp4") || baseName.EndsWith(".avi"))
        {
            throw new Exception($"Base name should be a directory name, not a file name: {baseName}");
        }

        // the baseName contains in order `series`, `season` in Sxx, `resolution`, `extra things`
        var regex = MyRegex();
        var match = regex.Match(baseName);

        if (!match.Success)
        {
            throw new Exception($"Could not extract series name and season number from base name: {baseName}");
        }
        
        matchInfo.Series = match.Groups["series"].Value.Trim();
        matchInfo.Provider = "Ember";
    }


    [GeneratedRegex(@"^(?<series>.+?)\s+S(?<season>\d{2})", RegexOptions.IgnoreCase, "en-US")]
    private static partial Regex MyRegex();
}


