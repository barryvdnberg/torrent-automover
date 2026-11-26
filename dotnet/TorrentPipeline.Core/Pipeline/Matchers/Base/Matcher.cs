namespace TorrentPipeline.Core.Pipeline.Matchers.Base;

using System.Text.RegularExpressions;
using TorrentPipeline.Core.Pipeline.Node.Base;
using TorrentPipeline.Core.Pipeline.Parsers;
using Logger = PipeLogger;

/// <summary>
/// Represents a base class for matchers that define regex patterns and matching logic.
/// Derived classes should implement the Pattern method to provide their specific regex pattern.
/// </summary>
internal abstract class Matcher
{
    protected virtual string Name 
    { 
        get
        {
            return GetType().Name;
        }
    }

    private Matcher? _next;
    private Func<string, MatchInfo?>? _matcher;

    /// <summary>
    /// Chains this matcher to the next matcher in the sequence.
    /// </summary>
    /// <param name="next">The next matcher in the sequence.</param>
    /// <returns>The next matcher in the sequence.</returns>
    internal Matcher Then(Matcher next)
    {
        _next = next;
        return next;
    }

    /// <summary>
    /// Defines the human readable regex used to match the file name.
    /// </summary>
    /// <returns>The regex pattern as a string.</returns>
    protected abstract string Pattern();

    /// <summary>
    /// Attempts to match the provided file name against the regex pattern defined by this matcher and any subsequent matchers in the chain.
    /// If a match is found, it returns a MatchInfo object containing the matched values; otherwise, it returns null.
    /// </summary>
    /// <param name="fileName">The name of the file to match.</param>
    /// <param name="baseName">The base name of the file, if applicable.</param>
    /// <returns>A MatchInfo object if a match is found; otherwise, null.</returns>
    internal MatchInfo? Match(string fileName, string? baseName = null)
    {
        var result = TryMatch(fileName);
        if (result is not null)
        {
            Logger.Debug($"MATCHER `{Name}` matched `{fileName}`");
            OnMatch(result, baseName);
            return result;
        }

        return _next?.Match(fileName, baseName);
    }

    protected MatchInfo? TryMatch(string fileName)
    {
        _matcher ??= BuildMatcher();
        return _matcher(fileName);
    }

    /// <summary>
    /// Called when a match is found. Override in derived classes to perform additional processing on the match info if needed.
    /// </summary>
    /// <param name="matchInfo">The match information.</param>
    /// <param name="baseName">The base name of the file, if applicable.</param>
    protected virtual void OnMatch(MatchInfo matchInfo, string? baseName = null)
    {
        // Override in derived classes to perform additional processing on the match info if needed.
    }

    private Func<string, MatchInfo?> BuildMatcher()
    {
        Node rootNode = AstParser.Parse(Pattern());
        Regex regex = NodeParser.Parse(rootNode);
        return PatternParser.Parse(regex, rootNode);
    }
}
