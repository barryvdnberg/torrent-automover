namespace TorrentPipeline.Core.Pipeline.Node;

using System.Text.RegularExpressions;
using TorrentPipeline.Core.Pipeline.Node.Base;

/// <summary>
/// Represents a node that captures a literal string from a regex match.
/// This node is used to match and extract specific literal values from the input string.
/// </summary>
/// <param name="value">The literal string value to capture.</param>
internal sealed class LiteralNode(string value) : Node
{
    /// <summary>
    /// Gets the literal string value to capture.
    /// This property holds the literal string that this node is responsible for matching in the regex pattern.
    /// </summary>
    internal string Value { get; } = value;

    internal override string Compile()
        => Regex.Escape(Value);
}