namespace TorrentPipeline.Core.Pipeline.Node;


/// <summary>
/// Represents a node that captures an episode number from a string and normalizes it to a 3-digit format.
/// For example, "5" becomes "005", "12" becomes "012"
/// </summary>
/// <param name="name">The name of the capture group.</param>
/// <param name="pattern">The regex pattern for the capture group, defaulting to "\d+" for numeric capture.</param>
internal class EpisodeNode(string name, string pattern = @"\d+") : CaptureNode(name, pattern)
{
    protected override string Transform(string value)
    {
        return value.PadLeft(3, '0');
    }
}