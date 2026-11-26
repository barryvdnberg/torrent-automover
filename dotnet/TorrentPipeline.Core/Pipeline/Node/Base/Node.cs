namespace TorrentPipeline.Core.Pipeline.Node.Base;

using System.Text.RegularExpressions;

/// <summary>
/// Represents a node in the abstract syntax tree (AST) used for parsing and matching patterns in episode file names.
/// 
/// This abstract class provides the base functionality for creating regex patterns and normalizing matches. Derived classes should implement the Compile method to define their specific regex representation.
/// </summary>
internal abstract class Node
{
    /// <summary>
    /// Compiles the node into a regex string representation.
    /// </summary>
    /// <returns>A string containing the regex pattern for this node.</returns>
    internal abstract string Compile();
    
    private Node? _next;

    /// <summary>
    /// Chains this node to the next node in the sequence, allowing for the creation of complex regex patterns by combining multiple nodes.
    /// </summary>
    /// <param name="next">The next node in the sequence.</param>
    /// <returns>The next node in the sequence.</returns>
    internal Node Then(Node next)
    {
        _next = next;
        return next;
    }
    
    /// <summary>
    /// Creates the full regex pattern by combining this node's pattern with the patterns of subsequent nodes.
    /// </summary>
    /// <returns>A string containing the full regex pattern.</returns>
    internal string CreateRegex()
    {
        var regex = Compile();
        if (_next is not null)
        {
             regex += _next.CreateRegex();
        }
        return regex;
    }

    /// <summary>
    /// Normalizes the match by applying any necessary transformations or adjustments.
    /// </summary>
    /// <param name="match">The regex match object.</param>
    /// <param name="matchInfo">The match information object.</param>
    internal virtual void NormalizeMatch(Match match, MatchInfo matchInfo)
    {
        _next?.NormalizeMatch(match, matchInfo);
    }

}