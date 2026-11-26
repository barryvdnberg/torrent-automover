namespace TorrentPipeline.Core.Pipeline.Node;

/// <summary>
/// Represents a node that captures a Roman numeral from a string and converts it to an integer.
/// For example, "IV" becomes "4", "XII" becomes "12".
/// </summary>
/// <param name="name">The name of the capture group.</param>
/// <param name="pattern">The regex pattern for the capture group, defaulting to "[IVXLC]+" for Roman numerals.</param>
internal class RomanNode(string name, string pattern = "[IVXLC]+") : SeasonNode(name, pattern)
{
    protected override string Transform(string value)
    {
        var intValue = RomanToInt(value);
        
        if (intValue.HasValue)
        {
            value = intValue.Value.ToString();
        }
        else
        {
            throw new InvalidOperationException($"Invalid Roman numeral '{value}' for capture group '{Name}'.");
        }

        return base.Transform(value);
    }

    private static int? RomanToInt(string roman)
    {
        var map = new Dictionary<char, int>
        {
            ['I'] = 1, ['V'] = 5, ['X'] = 10, ['L'] = 50, ['C'] = 100
        };

        var result = 0;
        var prev = 0;
        foreach (var c in roman.ToUpperInvariant().Reverse())
        {
            if (!map.TryGetValue(c, out var value)) return null;
            if (value < prev) result -= value;
            else result += value;
            prev = value;
        }
        return result > 0 ? result : null;
    }
}