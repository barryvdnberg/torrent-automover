namespace TorrentPipeline.Core.Pipeline.Parsers;

using TorrentPipeline.Core.Pipeline.Node;
using TorrentPipeline.Core.Pipeline.Node.Base;
using TorrentPipeline.Core.Pipeline.Tokens;

/// <summary>
/// Parses a human readable pattern string into a tree of Node objects that can be used to match and extract information from an input string.
/// Charcters outside of %...% are treated as literal text. Characters inside of %...% are treated as tokens that can be matched and extracted from.
/// 
/// Supported tokens:
/// * %provider%            - lazy capture for the release group, normalizes _ to space
/// * %series%              - lazy capture for the series name
/// * %episode%             - capture for the episode number
/// * %season%              - capture for the season number
///   * season can also be modified with the following modifiers:
///     * ordinal             - captures the season number from "2nd season" / "3rd season"
///     * roman               - captures the season number from Roman numerals (II, III, IX)
/// 
/// * Supported modifiers:
///   * optional              - makes the token optional
///   * prefixed              - requires a specific prefix before the token
/// 
/// </summary>
internal static class AstParser
{
    private const string OptionalModifier = "optional";
    private const string PrefixedModifier = "prefixed";

    // Adding a new token: one entry here - valid modifiers and the node builder are co-located.
    private record TokenDefinition(HashSet<string> ValidModifiers, Func<List<string>, Node> Build);

    private static readonly Dictionary<string, TokenDefinition> Tokens = new()
    {
        ["provider"] = new([], _ => T.Provider()),
        ["series"]   = new([], _ => T.Series()),
        ["episode"]  = new(
            ["eyy"],
            mods => mods.Contains("eyy") ? T.EpisodeEyy() : T.Episode()
        ),
        ["season"]   = new(
            ["ordinal", "roman", "sxx"],
            mods => mods.Contains("ordinal") ? T.SeasonOrdinal()
                  : mods.Contains("roman")   ? T.SeasonRoman()
                  : mods.Contains("sxx")     ? T.SeasonSxx()
                  : T.Season()
        ),
    };

    internal static Node Parse(string pattern)
        => new ParseContext(pattern).Parse();

    private sealed class ParseContext(string pattern)
    {
        private int _i = 0;
        private readonly HashSet<string> _usedCaptures = [];

        internal Node Parse()
        {
            Node root = Next();
            Node current = root;
            while (_i < pattern.Length)
                current = current.Then(Next());
            return root;
        }

        private Node Next()
        {
            if (TryReadToken(out var parts))
                return BuildTokenNode(parts!, prefix: null);

            if (pattern[_i] == ' ')
            {
                var split = ReadSplit();
                if (TryReadToken(out var tokenParts))
                    return BuildTokenNode(tokenParts!, prefix: split);
                return split;
            }

            return new LiteralNode(pattern[_i++].ToString());
        }

        private SplitNode ReadSplit()
        {
            if (_i + 2 < pattern.Length && pattern[_i + 1] == '-' && pattern[_i + 2] == ' ')
            {
                _i += 3;
                return new(SplitType.Dash);
            }
            _i++;
            return new(SplitType.Space);
        }

        private bool TryReadToken(out List<string>? parts)
        {
            parts = null;
            if (_i >= pattern.Length || pattern[_i] != '%') return false;

            int end = pattern.IndexOf('%', _i + 1);
            if (end < 0)
                throw new FormatException($"Unclosed '%' in pattern at position {_i}.");

            string token = pattern[(_i + 1)..end];
            if (string.IsNullOrWhiteSpace(token))
                throw new FormatException($"Empty token '%% ' at position {_i}.");

            parts = [.. token.Split(':')];
            _i = end + 1;
            return true;
        }

        private Node BuildTokenNode(List<string> parts, Node? prefix)
        {
            bool optional = parts.Remove(OptionalModifier);

            if (parts.Count == 0)
                throw new FormatException(
                    $"'{OptionalModifier}' must be combined with a token name, e.g. '%season:{OptionalModifier}%'.");

            string name = parts[0];
            var mods = parts.Skip(1).ToList();

            if (!Tokens.TryGetValue(name, out var def))
                throw new NotSupportedException(
                    $"Unknown token '%{name}%'. Valid tokens: {string.Join(", ", Tokens.Keys)}.");

            string? explicitPrefix = ExtractPrefixedModifier(mods, name);
            ValidateMods(name, mods, def.ValidModifiers);
            RegisterCapture(name);

            Node inner = def.Build(mods);

            if (!string.IsNullOrEmpty(explicitPrefix))
                inner = new SequenceNode([new LiteralNode(explicitPrefix), inner]);

            if (prefix is not null)
                inner = new SequenceNode([prefix, inner]);

            return optional ? new OptionalNode(inner) : inner;
        }

        private static string? ExtractPrefixedModifier(List<string> mods, string tokenName)
        {
            var prefixedMods = mods
                .Where(m => m.StartsWith($"{PrefixedModifier}(", StringComparison.Ordinal))
                .ToList();

            if (prefixedMods.Count == 0)
                return null;

            if (prefixedMods.Count > 1)
                throw new NotSupportedException(
                    $"Token '%{tokenName}%' can only contain one '{PrefixedModifier}(...)' modifier.");

            var prefixed = prefixedMods[0];
            mods.Remove(prefixed);

            if (!prefixed.EndsWith(')'))
                throw new FormatException(
                    $"Token '%{tokenName}%' has malformed '{PrefixedModifier}' modifier. Expected '{PrefixedModifier}(text)'.");

            string value = prefixed[$"{PrefixedModifier}(".Length..^1];
            if (string.IsNullOrWhiteSpace(value))
                throw new FormatException(
                    $"Token '%{tokenName}%' has empty '{PrefixedModifier}' value. Use e.g. '{PrefixedModifier}(S)'.");

            return value;
        }

        private static void ValidateMods(string name, List<string> mods, HashSet<string> valid)
        {
            var unknown = mods.Where(m => !valid.Contains(m)).ToList();
            if (unknown.Count > 0)
            {
                var tokenLike = unknown.Where(u => Tokens.ContainsKey(u)).ToList();
                if (tokenLike.Count > 0)
                    throw new NotSupportedException(
                        $"Token '%{name}%' cannot contain other token names as modifiers: {string.Join(", ", tokenLike)}.");

                throw new NotSupportedException(
                    $"Token '%{name}%' does not support modifier(s): {string.Join(", ", unknown)}. " +
                    $"Valid: {(valid.Count > 0 ? string.Join(", ", valid) : "(none)")}, plus optional '{PrefixedModifier}(...)'.");
            }

            if (mods.Contains("ordinal") && mods.Contains("roman"))
                throw new NotSupportedException(
                    $"Token '%{name}%' cannot combine 'ordinal' and 'roman'.");
        }

        private void RegisterCapture(string name)
        {
            if (!_usedCaptures.Add(name))
                throw new InvalidOperationException(
                    $"Token '%{name}%' appears more than once. Each capture may only be used once per pattern.");
        }
    }
}
