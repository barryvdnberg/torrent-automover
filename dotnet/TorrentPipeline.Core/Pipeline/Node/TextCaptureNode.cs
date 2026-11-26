namespace TorrentPipeline.Core.Pipeline.Node;

/// <summary>
/// Represents a node that captures text from a string and normalizes it by replacing underscores with spaces and trimming whitespace.
/// </summary>
/// <param name="name">The name of the capture group.</param>
/// <param name="pattern">The regex pattern to match the text.</param>
internal class TextCaptureNode(string name, string pattern) : CaptureNode(name, pattern)
{
    protected override string Transform(string value)
    {
        return value.Replace('_', ' ').Trim();
    }
}