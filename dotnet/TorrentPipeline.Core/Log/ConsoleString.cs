namespace TorrentPipeline.Core.Log;
using System.Text;

public enum TruncateMode
{
    PreferPrefixAndSuffix,
    PreferMiddle
}
public enum TruncatePosition
{
    Prefix,
    Middle,
    Suffix
}


public sealed class ConsoleString(string text)
{
    public override string ToString() => CalculateString();

    // allow implicit conversion from string to ConsoleString and vice versa for convenience
    public static implicit operator ConsoleString(string text) => new(text);
    public static implicit operator string(ConsoleString consoleString) => consoleString.ToString();

    /// <summary>
    /// The original string that was passed to the constructor.
    /// </summary>
    private readonly string _text = text;
    /// <summary>
    /// The prefix to be before the supplied text. 
    /// </summary>
    private string _prefix = string.Empty;
    /// <summary>
    /// The suffix to be added after the supplied text.
    /// </summary>
    private string _suffix = string.Empty;

    /// <summary>
    /// If true, the string will be truncated from the end. If false, it will be truncated from the start.
    /// </summary>
    private bool _readTextFromEnd = true;
    /// <summary>
    /// If true, the prefix will be truncated from the end. If false, it will be truncated from the start.
    /// </summary>
    private bool _readPrefixFromEnd = false;
    /// <summary>
    /// If true, the suffix will be truncated from the end. If false, it will be truncated from the start.
    /// </summary>
    private bool _readSuffixFromEnd = false;
    
    /// <summary>
    /// The minimum length of the string after truncation. If the string is shorter than this length, it will not be truncated.
    /// </summary>
    private const int _minimumTruncateLength = 15;

    /// <summary>
    /// The mode to use when truncating the string if needed.
    /// </summary>
    private TruncateMode _truncateMode = TruncateMode.PreferPrefixAndSuffix;

    /// <summary>
    /// The default console length to use for truncation. This can be set to the actual console width or any other desired length. The default value is 80, which is the typical width of an old console for compatibility.
    /// </summary>
    private static int _defaultConsoleLength = 200;

    /// <summary>
    /// Sets the default console length to the specified length.
    /// </summary>
    /// <param name="length"></param>
    public static void SetDefaultConsoleLength(int length)
    {
        _defaultConsoleLength = length;
    }
    
    /// <summary>
    /// Sets the default console length to the current console window width. If the console window width cannot be determined, it defaults to 80.
    /// </summary>
    public static void SetDefaultConsoleLength()
    {
        try
        {
            _defaultConsoleLength = Console.WindowWidth;
        }
        catch
        {
            // If we can't get the console width, we'll just use the default value of 80.
            _defaultConsoleLength = 80;
        }
    }
    
    /// <summary>
    /// The length of the string to be displayed in the console. If the string is longer than this length, it will be truncated.
    /// </summary>
    private int _consoleLength = _defaultConsoleLength;

    public ConsoleString Chars(int length)
    {
        _consoleLength = length;
        return this;
    }

    public ConsoleString Prefix(string prefix)
    {
        _prefix = prefix;
        return this;
    }

    public ConsoleString Suffix(string suffix)
    {
        _suffix = suffix;
        return this;
    }

    public ConsoleString AddBytes(long bytes)
    {
        if (_suffix.Length > 0)
        {
            _suffix = $"({_suffix} {bytes} bytes)";
        }
        else
        {
            _suffix = $"({bytes} bytes)";
        }
        return this;
    }

    public ConsoleString Mode(TruncateMode mode)
    {
        _truncateMode = mode;
        return this;
    }

    public ConsoleString ReadTextFromEnd(bool readFromEnd = true)
    {
        _readTextFromEnd = readFromEnd;
        return this;
    }

    public ConsoleString ReadPrefixFromEnd(bool readFromEnd = true)
    {
        _readPrefixFromEnd = readFromEnd;
        return this;
    }

    public ConsoleString ReadSuffixFromEnd(bool readFromEnd = true)
    {
        _readSuffixFromEnd = readFromEnd;
        return this;
    }
    
    private string CalculateString()
    {

        Dictionary<TruncatePosition, string> parts = CreateDictionary(_prefix, _text, _suffix);

        ApplyTruncatePreference(parts);

        Queue<string> orderedParts = new();
        if (parts.TryGetValue(TruncatePosition.Prefix, out string? value))
        {
            orderedParts.Enqueue(value);
        }
        if (parts.TryGetValue(TruncatePosition.Middle, out value))
        {
            orderedParts.Enqueue(value);
        }
        if (parts.TryGetValue(TruncatePosition.Suffix, out value))
        {
            orderedParts.Enqueue(value);
        }

        string result = string.Join(" ", orderedParts);

        // if after truncation the string is still longer than the console length, truncate it from the end and add "..." to indicate truncation
        // if (result.Length > _consoleLength - 3)
        // {
        //     result = result[..(_consoleLength - 3)] + "...";
        // }

        return result;
    }

    private void ApplyTruncatePreference(Dictionary<TruncatePosition, string> parts)
    {
        foreach (KeyValuePair<TruncatePosition, string> pair in parts)
        {
            int totalLength = parts.Values.Sum(s => s.Length) + parts.Count - 1;

            if (totalLength <= _consoleLength)
            {
                // no additional truncation is needed, we can exit the loop early
                return;
            }

            int charactersToRemove = totalLength - _consoleLength;

            if (_truncateMode == TruncateMode.PreferPrefixAndSuffix)
            {
                if (pair.Key == TruncatePosition.Middle)
                {
                    parts[TruncatePosition.Middle] = TruncateString(
                        pair, 
                        charactersToRemove, 
                        _readTextFromEnd
                    );
                }

                break;
            }

            if (_truncateMode == TruncateMode.PreferMiddle)
            {
                if (pair.Key == TruncatePosition.Prefix || pair.Key == TruncatePosition.Suffix)
                {
                    parts[pair.Key] = TruncateString(
                        pair, 
                        charactersToRemove, 
                        pair.Key == TruncatePosition.Prefix ? _readPrefixFromEnd : _readSuffixFromEnd
                    );
                }

                break;
            }

        }
    }

    private static string TruncateString(KeyValuePair<TruncatePosition, string> pair, int charactersToRemove, bool readFromEnd)
    {
        string value = pair.Value;
        int valueLength = value.Length;

        // Adjust for the "..." that will be added to the truncated string.
        int minimumTruncateAdjusted = _minimumTruncateLength + 3;
        int charactersToRemoveAdjusted = charactersToRemove + 3;

        if (valueLength <= minimumTruncateAdjusted)
        {
            return value; // no truncate possible
        }

        if (readFromEnd)
        {
            int position = Math.Min(valueLength - minimumTruncateAdjusted, charactersToRemoveAdjusted);
            return "..." + value[position..];
        }
        else
        {
            int position = Math.Max(minimumTruncateAdjusted, valueLength - charactersToRemoveAdjusted);
            return value[..position] + "...";
        }
    }

    private static Dictionary<TruncatePosition, string> CreateDictionary(string prefix, string middle, string suffix)
    {
        Dictionary<TruncatePosition, string> dict = new()
        {
            { TruncatePosition.Middle, middle },
        };

        if (!string.IsNullOrEmpty(prefix))
        {
            dict.Add(TruncatePosition.Prefix, prefix);
        }

        if (!string.IsNullOrEmpty(suffix))
        {
            dict.Add(TruncatePosition.Suffix, suffix);
        }

        return dict;
    }

}