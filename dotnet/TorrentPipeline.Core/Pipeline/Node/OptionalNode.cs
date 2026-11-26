namespace TorrentPipeline.Core.Pipeline.Node;

using System.Text.RegularExpressions;
using TorrentPipeline.Core.Pipeline.Node.Base;

/// <summary>
/// Represents a node that captures an optional regex pattern.
/// This node is used to match and extract specific values from the input string that may or may not be present, allowing for flexible pattern matching.
/// </summary>
/// <param name="inner">The node to be made optional.</param>
internal sealed class OptionalNode(Node inner) : Node
{
    /// <summary>
    /// Gets the inner node that is made optional.
    /// This property holds the node that this OptionalNode wraps.
    /// </summary>
    internal Node Inner { get; } = inner;

    internal override string Compile()
    {
        return $"(?:{Inner.Compile()})?";
    }

    internal override void NormalizeMatch(Match match, MatchInfo matchInfo)
    {
        base.NormalizeMatch(match, matchInfo);
        Inner.NormalizeMatch(match, matchInfo);
    }
}
