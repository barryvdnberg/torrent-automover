namespace TorrentPipeline.Core.Pipeline.Matchers;

using TorrentPipeline.Core.Pipeline.Matchers.Base;

/// <summary>
/// Matches filenames in provided custom pattern format
/// </summary>
internal class CustomPattern(string pattern): Matcher
{
    protected override string Pattern()
    {
        return pattern;
    }
}


