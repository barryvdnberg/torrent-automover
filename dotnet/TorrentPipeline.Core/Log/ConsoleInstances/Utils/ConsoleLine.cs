namespace TorrentPipeline.Core.Log.ConsoleInstances.Utils;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

public partial class ConsoleLine([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params object?[] args)
{
    private readonly int MaxLength = ConsoleInstance.BufferWidth > 80 ? Math.Max(80, ConsoleInstance.BufferWidth - 10) : 80;
    private const int MinimumArgumentLength = 10;
    private const string Ellipsis = "...";

    private static readonly Regex PlaceholderRegex =
        MyRegex();

    [GeneratedRegex(@"\{(\d+)(?:[^}]*)\}", RegexOptions.Compiled)]
    private static partial Regex MyRegex();

    private readonly string _format = format;
    private readonly object?[] _args = args;
    private bool _truncateArgumentsFromStart = true;
    private bool _truncateLineFromStart = false;

    public static implicit operator string(ConsoleLine line) => line.ToString();
    public static implicit operator ConsoleLine(string value) => new(value);

    public ConsoleLine(string? value): this(value ?? string.Empty, [])
    {
    }

    public ConsoleLine TruncateArgumentsStart(bool value = true)
    {
        _truncateArgumentsFromStart = value;
        return this;
    }
    public ConsoleLine TruncateArgumentsEnd(bool value = true)
    {
        _truncateArgumentsFromStart = !value;
        return this;
    }

    public ConsoleLine TruncateLineStart(bool value = true)
    {
        _truncateLineFromStart = value;
        return this;
    }
    public ConsoleLine TruncateLineEnd(bool value = true)
    {
        _truncateLineFromStart = !value;
        return this;
    }

    public override string ToString()
    {
        if (_args.Length == 0)
        {
            return Truncate(_format, MaxLength, _truncateLineFromStart);
        }

        var result = string.Format(_format, _args);

        if (result.Length <= MaxLength)
        {
            return result;
        }

        var stringArguments = GetStringArguments();

        if (stringArguments.Count == 0)
        {
            return Truncate(result, MaxLength, _truncateLineFromStart);
        }

        var truncatedArgs = (object?[])_args.Clone();

        TruncateArguments(truncatedArgs, stringArguments);

        result = string.Format(_format, truncatedArgs);

        return result.Length <= MaxLength
            ? result
            : Truncate(result, MaxLength, _truncateLineFromStart);
    }

    private List<int> GetStringArguments()
    {
        var arguments = new List<int>();

        foreach (Match match in PlaceholderRegex.Matches(_format))
        {
            var index = int.Parse(match.Groups[1].Value);

            if (index >= _args.Length ||
                _args[index] is not string value ||
                value.Length < MinimumArgumentLength ||
                arguments.Contains(index))
            {
                continue;
            }

            arguments.Add(index);
        }

        return arguments;
    }

    private void TruncateArguments(
        object?[] args,
        List<int> stringArguments)
    {
        var result = string.Format(_format, args);
        var excess = result.Length - MaxLength;

        if (excess <= 0)
        {
            return;
        }

        var reductions = new Dictionary<int, int>();

        while (excess > 0)
        {
            var candidates = stringArguments
                .Where(index =>
                {
                    var value = (string)args[index]!;

                    var reduction =
                        reductions.GetValueOrDefault(index);

                    return value.Length - reduction >
                           MinimumArgumentLength + Ellipsis.Length;
                })
                .ToList();

            if (candidates.Count == 0)
            {
                break;
            }

            // Reduce all candidates by roughly the same amount.
            var amount = Math.Max(1, excess / candidates.Count);

            foreach (var index in candidates)
            {
                if (excess <= 0)
                {
                    break;
                }

                var value = (string)args[index]!;

                var currentReduction =
                    reductions.GetValueOrDefault(index);

                var maxReduction =
                    value.Length -
                    MinimumArgumentLength -
                    Ellipsis.Length;

                var reduction = Math.Min(amount, maxReduction);

                if (reduction <= 0)
                {
                    continue;
                }

                reductions[index] = currentReduction + reduction;

                excess -= reduction;
            }
        }

        foreach (var (index, reduction) in reductions)
        {
            var value = (string)args[index]!;

            args[index] = Truncate(
                value,
                value.Length - reduction,
                _truncateArgumentsFromStart);

        }
    }

    private static string Truncate(string value, int maxLength, bool truncateFromStart)
    {
        if (value.Length <= maxLength)
        {
            return value;
        }

        if (maxLength <= Ellipsis.Length)
        {
            return Ellipsis[..maxLength];
        }

        var contentLength = maxLength - Ellipsis.Length;

        return truncateFromStart
            ? Ellipsis + value[^contentLength..]
            : value[..contentLength] + Ellipsis;
    }
}