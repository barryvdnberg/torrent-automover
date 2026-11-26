namespace TorrentPipeline.Core.Pipeline.Node;

/// <summary>
/// Represents a node that captures a season number from a string and normalizes it to a 2-digit format.
/// For example, "1" becomes "01", "12" becomes "12"
/// </summary>
/// <param name="name">The name of the capture group.</param>
/// <param name="pattern">The regex pattern for the capture group.</param>
internal class SeasonNode(string name, string pattern = @"\d+") : CaptureNode(name, pattern)
{
    protected override string Transform(string value)
    {
        return string.IsNullOrEmpty(value) ? "01" : value.PadLeft(2, '0');
    }
}