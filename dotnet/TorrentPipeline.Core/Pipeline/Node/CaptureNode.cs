namespace TorrentPipeline.Core.Pipeline.Node;

using System.Text.RegularExpressions;
using TorrentPipeline.Core.Pipeline.Node.Base;

/// <summary>
/// Represents a capture group in the regex pattern, allowing for the extraction of specific parts of the matched string.
/// 
/// The CaptureNode class extends the Node class and provides functionality to define a named capture group in the regex pattern. It allows for the extraction of matched values and their normalization into a MatchInfo object.
/// </summary>
/// <param name="name">The name of the capture group.</param>
/// <param name="pattern">The regex pattern for the capture group.</param>
internal class CaptureNode(string name, string pattern) : Node
{
    /// <summary>
    /// Gets the name of the capture group.
    /// </summary>
    internal string Name { get; } = name;

    /// <summary>
    /// Gets the regex pattern for the capture group.
    /// </summary>
    internal string Pattern { get; } = pattern;

    internal override string Compile()
        => $"(?<{Name}>{Pattern})";

    internal override void NormalizeMatch(Match match, MatchInfo matchInfo)
    {
        base.NormalizeMatch(match, matchInfo);
        var value = Extract(match);
        Apply(matchInfo, value);
    }

    /// <summary>
    /// Extracts the value of the capture group from the regex match.
    /// This method retrieves the value of the named capture group from the provided Match object. If the group is not successful, it returns an empty string.
    /// </summary>
    /// <param name="match">The regex match object.</param>
    /// <returns>The value of the capture group, or an empty string if the group is not successful.</returns>
    protected virtual string Extract(Match match)
    {
        var group = match.Groups[Name];
        return group.Success ? group.Value : string.Empty;
    }

    /// <summary>
    /// Applies the extracted value to the MatchInfo object.
    /// This method sets the value of the capture group in the MatchInfo object using the provided name and the transformed value. 
    /// </summary>
    /// <param name="matchInfo">The MatchInfo object to apply the value to.</param>
    /// <param name="value">The value to apply to the MatchInfo object.</param>
    protected virtual void Apply(MatchInfo matchInfo, string value)
    {
        matchInfo.Set(Name, Transform(value));
    }

    /// <summary>
    /// Transforms the extracted value before applying it to the MatchInfo object.
    /// </summary>
    /// <param name="value">The extracted value from the regex match.</param>
    /// <returns>The transformed value to be applied to the MatchInfo object.</returns>
    protected virtual string Transform(string value)
    {
        return value;
    }
}