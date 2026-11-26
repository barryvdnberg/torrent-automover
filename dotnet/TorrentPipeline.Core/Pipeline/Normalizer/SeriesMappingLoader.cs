using System.Text.Json;
using System.Text.Json.Serialization;
using TorrentPipeline.Core.Configuration;

namespace TorrentPipeline.Core.Pipeline.Normalizer;

public static class SeriesMappingLoader
{
    public static Dictionary<string, SeriesMapping> Load()
    {
        string path = JsonConfig.GetPath("series-mappings.json");

        if (!File.Exists(path))
            return new(StringComparer.OrdinalIgnoreCase);

        return Parse(File.ReadAllText(path));
    }

    public static Dictionary<string, SeriesMapping> Parse(string json)
    {
        var entries = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
        var mappings = new Dictionary<string, SeriesMapping>(StringComparer.OrdinalIgnoreCase);
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };

        foreach (var (key, value) in entries ?? [])
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new JsonException("Series mapping keys must not be empty.");

            SeriesMapping mapping = value.ValueKind switch
            {
                JsonValueKind.String => new SeriesMapping { Series = value.GetString() },
                JsonValueKind.Object => value.Deserialize<SeriesMapping>(options)!,
                _ => throw new JsonException($"Mapping '{key}' must be an object or a series-name string.")
            };

            if (!mappings.TryAdd(key, mapping))
                throw new JsonException($"Duplicate series mapping key: '{key}'.");
        }

        return mappings;
    }
}
