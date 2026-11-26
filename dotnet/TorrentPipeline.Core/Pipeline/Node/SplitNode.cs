namespace TorrentPipeline.Core.Pipeline.Node;

using TorrentPipeline.Core.Pipeline.Node.Base;

/// <summary>
/// Represents a node that captures a split pattern and applies it to the regex.
/// </summary>
/// <param name="type">The type of split to be performed.</param>
internal sealed class SplitNode(SplitType type) : Node
{
    private SplitType Type { get; } = type;

    internal override string Compile()
        => Type switch
        {
            SplitType.Space => @"[\s_]",
            SplitType.Dash  => @"[\s_]-[\s_]",
            _ => throw new NotSupportedException()
        };
}

/// <summary>
/// Specifies the type of split to be performed by a SplitNode.
/// </summary>
internal enum SplitType
{
    /// <summary>
    /// Specifies that the split should occur on whitespace or underscores.
    /// </summary>
    Space,
    /// <summary>
    /// Specifies that the split should occur on whitespace or underscores followed by a dash and then whitespace or underscores.
    /// </summary>
    Dash
}