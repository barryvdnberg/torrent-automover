using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TorrentPipeline.Core.Pipeline.Normalizer;

public sealed class SeriesMapping
{
    public string? Series { get; init; }
    public string? Provider { get; init; }
    public NumberAdjustment? Season { get; init; }
    public NumberAdjustment? Episode { get; init; }

    public void Apply(MatchInfo info)
    {
        // Resolve both numbers before changing the match, so invalid adjustments leave it intact.
        string season = Season?.Apply(info.Season, "season") ?? info.Season;
        string episode = Episode?.Apply(info.Episode, "episode") ?? info.Episode;
        info.Series = Series ?? info.Series;
        info.Provider = Provider ?? info.Provider;
        info.Season = season;
        info.Episode = episode;
    }
}

/// <summary>A signed string is an offset; an unsigned string or JSON number is an absolute value.</summary>
[JsonConverter(typeof(NumberAdjustmentConverter))]
public sealed record NumberAdjustment(int Value, bool IsRelative)
{
    public string Apply(string current, string field)
    {
        long result = Value;
        if (IsRelative)
        {
            if (!int.TryParse(current, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                throw new InvalidOperationException($"Cannot adjust {field}: '{current}' is not a non-negative integer.");

            result += number;
        }

        if (result < 0 || result > int.MaxValue)
            throw new InvalidOperationException($"The mapping produces an out-of-range {field}: {result}.");

        int minimumWidth = field switch
        {
            "season" => 2,
            "episode" => 3,
            _ => 0
        };

        // Preserve existing padding, including widths larger than the node defaults.
        return result.ToString(CultureInfo.InvariantCulture)
            .PadLeft(Math.Max(current.Length, minimumWidth), '0');
    }
}

public sealed class NumberAdjustmentConverter : JsonConverter<NumberAdjustment>
{
    public override NumberAdjustment Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int absolute) && absolute >= 0)
            return new(absolute, false);

        if (reader.TokenType == JsonTokenType.String)
        {
            string text = reader.GetString()!.Trim();
            bool relative = text.StartsWith('+') || text.StartsWith('-');
            string digits = relative ? text[1..] : text;
            if (digits.Length > 0 && digits.All(char.IsAsciiDigit) &&
                int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value))
                return new(value, relative);
        }

        throw new JsonException("Season and episode must be non-negative integers or signed string offsets such as '+5' or '-2'.");
    }

    public override void Write(Utf8JsonWriter writer, NumberAdjustment value, JsonSerializerOptions options)
    {
        if (value.IsRelative)
            writer.WriteStringValue(value.Value.ToString("+0;-0;+0", CultureInfo.InvariantCulture));
        else
            writer.WriteNumberValue(value.Value);
    }
}
