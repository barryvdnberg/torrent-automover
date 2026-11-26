namespace TorrentPipeline.Core.Pipeline.Normalizer;

public sealed class MatchInfoNormalizer : IDisposable
{
    private readonly KeyValuePair<string, SeriesMapping>[] _seriesMappings;

    public MatchInfoNormalizer(
        IReadOnlyDictionary<string, SeriesMapping> seriesMappings)
    {
        _seriesMappings = seriesMappings.OrderByDescending(entry => entry.Key.Length).ToArray();
        EpisodeRenamer.AfterMatchCreated += Normalize;
    }

    public void Normalize(MatchInfo info)
    {
        foreach (var (name, mapping) in _seriesMappings)
        {
            if (!info.Series.Contains(name, StringComparison.OrdinalIgnoreCase))
                continue;

            mapping.Apply(info);
            return;
        }
    }

    public void Dispose()
    {
        EpisodeRenamer.AfterMatchCreated -= Normalize;
    }
}
