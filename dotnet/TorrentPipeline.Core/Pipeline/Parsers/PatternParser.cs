namespace TorrentPipeline.Core.Pipeline.Parsers;

using System.Text.RegularExpressions;
using TorrentPipeline.Core.Pipeline.Node.Base;

/// <summary>
/// Parses a human-readable pattern string into a match function.
///
/// Syntax:
///   Text outside %% is treated as a literal (regex-escaped).
///   %token% or %token:modifier% is replaced with the corresponding regex.
///   _ inside capture tokens is treated as equivalent to whitespace.
///
/// Supported tokens:
///   %provider%            - lazy capture for the release group, normalizes _ to space
///   %series%              - lazy capture for the series name, normalizes _ to space
///   %episode%             - numeric capture  \d+
///   %season%              - optional numeric season with implicit leading space
///   %season:ordinal%      - optional "2nd season" / "3rd season", captures the number
///   %season:roman%        - optional Roman numeral season (II, III, IX...), converts to number
/// 
///  All tokens also accept the optional modifier, e.g. %season:optional%
/// </summary>
internal static class PatternParser
{
    internal static Func<string, MatchInfo?> Parse(Regex regex, Node rootNode)
    {
        return fileName =>
        {
            var match = regex.Match(fileName);
            if (!match.Success)
                return null;

            Console.WriteLine(regex.ToString());
            var matchInfo = new MatchInfo();

            rootNode.NormalizeMatch(match, matchInfo);

            return matchInfo;
        };
    }
}
