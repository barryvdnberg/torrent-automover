namespace TorrentPipeline.Core.Pipeline.Parsers;

using System.Text.RegularExpressions;
using TorrentPipeline.Core.Pipeline.Node.Base;

/// <summary>
/// Parses a Node tree into a Regex object.
/// This class is responsible for converting a Node tree, which represents a structured pattern, into a Regex object that can be used for matching strings.
/// </summary>
internal static class NodeParser
{
    internal static Regex Parse(Node rootNode)
    {
        var regexStr = rootNode.CreateRegex();

        Regex regex = new ($"^{regexStr}", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        
        return regex;
    }
}
