namespace TorrentPipeline.Core.Pipeline.Node;

using System.Text.RegularExpressions;
using TorrentPipeline.Core.Pipeline.Node.Base;

/// <summary>
/// Represents a node that captures a sequence of nodes and applies them in sequence to the regex pattern.
/// </summary>
/// <param name="children">The child nodes to be concatenated in sequence.</param>
internal sealed class SequenceNode(IEnumerable<Node> children) : Node
{
    private List<Node> Children { get; } = [.. children];

    internal override string Compile()
        => string.Concat(Children.Select(c => c.Compile()));

    internal override void NormalizeMatch(Match match, MatchInfo matchInfo)
    {
        base.NormalizeMatch(match, matchInfo);
        foreach (var child in Children)
        {
            child.NormalizeMatch(match, matchInfo);
        }
    }
}