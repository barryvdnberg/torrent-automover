namespace TorrentPipeline.Core.Pipeline.Node;

using TorrentPipeline.Core.Pipeline.Node.Base;

/// <summary>
/// Represents a node that captures a raw regex pattern.
/// This node is used to match and extract specific values from the input string using a raw regex pattern.
/// For example (st|nd|rd|th) will match "st", "nd", "rd", or "th" in the input string.
/// </summary>
/// <param name="regex">The raw regex pattern to capture.</param>
internal sealed class RawNode(string regex) : Node
{
    internal override string Compile() => regex;
}
