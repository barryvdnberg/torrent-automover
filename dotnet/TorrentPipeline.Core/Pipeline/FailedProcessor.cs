namespace TorrentPipeline.Core.Pipeline;
using Matchers.Base;
using Logger = PipeLogger;


public static class FailedProcessor
{
    public static void Process(string? pattern = null)
    {
        Matcher matcher;
        if (pattern != null)
        {
            matcher = MatchingChain.BuildChain(pattern);
        }
        else
        {
            matcher = MatchingChain.BuildChain();
        }

        string[] paths = new[] { "series", "movies" };
        
        foreach (string category in paths)
        {
            var path = Path.Combine(PipelineConfig.Current.FailedPath, category);
            Dispatcher.Run(path, category, matcher, deleteOriginal: true);
        }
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

