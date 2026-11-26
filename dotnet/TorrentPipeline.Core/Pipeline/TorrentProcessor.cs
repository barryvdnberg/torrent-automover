namespace TorrentPipeline.Core.Pipeline;
using Matchers.Base;
using Logger = PipeLogger;
using TorrentPipeline.Core.Pipeline.Normalizer;

/// <summary>
/// Processes torrents by validating their properties and calling the appropriate file dispatcher based on their category.
/// </summary>
public static class TorrentProcessor
{
    public static void Process(string hash, string name, string path, bool isPrivate)
    {
        Logger.Debug($"HASH=\"{hash}\"");
        Logger.Debug($"NAME=\"{name}\"");
        Logger.Debug($"PATH=\"{path}\"");

        if (isPrivate)
        {
            Logger.Fatal("SKIP private torrent");
            return;
        }

        // path should already contain the category, completePath is not needed
        var category = ResolveCategory(path);

        Logger.Debug($"CATEGORY=\"{category}\"");

        if (category == "failed")
        {
            Logger.Fatal("SKIP unknown category");
            return;
        }
        
        string completePath = Path.Combine(path, name);
        Logger.Debug($"COMPLETE PATH=\"{completePath}\"");

        Logger.Debug("All torrent checks passed, dispatching files to renamer");

        Matcher matcher = MatchingChain.BuildChain();

        var mappings = SeriesMappingLoader.Load();
        using var normalizer = new MatchInfoNormalizer(mappings);
        Dispatcher.Run(completePath, category, matcher, name);
        // TorrentDispatcher.Run(name, category, completePath);
    }

    private static string ResolveCategory(string path)
    {
        path = path.ToLowerInvariant();

        if (path.Contains("/series")) return "series";
        if (path.Contains("/movies")) return "movies";
        if (path.Contains("/other")) return "other";

        return "failed";
    }
}

