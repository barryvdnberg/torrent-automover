namespace TorrentPipeline.Core.Pipeline;
using Matchers.Base;
using Logger = PipeLogger;

/// <summary>
/// Dispatches files to the EpisodeRenamer for processing based on their category and matching chain.
/// </summary>
internal class Dispatcher
{
    /// <summary>
    /// Dispatches a list of files to the EpisodeRenamer for processing based on their category and matching chain.
    /// </summary>
    /// <param name="files">The list of files to be processed.</param>
    /// <param name="category">The category of the files (e.g., series, movies, other).</param>
    /// <param name="matchChain">The matching chain used for renaming episodes.</param>
    /// <param name="baseName">The optional base name for the files. Used for detecting special match patterns.</param>
    /// <param name="deleteOriginal">Indicates whether to delete the original files after processing.</param>
    internal static void Run(List<string> files, string category, Matcher matchChain, string? baseName = null, bool deleteOriginal = false)
    {
        Logger.Debug(baseName != null
            ? $"DISPATCH {files.Count} file(s) from \"{baseName}\""
            : $"DISPATCH {files.Count} file(s)");
        
        foreach (var file in files)
        {
            try
            {
                EpisodeRenamer.Process(file, category, matchChain, baseName);
                if (deleteOriginal)
                {
                    File.Delete(file);
                    Logger.Info($"DISPATCH deleted original file \"{Path.GetFileName(file)}\"");
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"DISPATCH ERROR \"{Path.GetFileName(file)}\": {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Dispatches files from a specified path to the EpisodeRenamer for processing based on their category and matching chain.
    /// </summary>
    /// <param name="path">The path containing the files to be processed.</param>
    /// <param name="category">The category of the files (e.g., series, movies, other).</param>
    /// <param name="matcher">The matching chain used for renaming episodes.</param>
    /// <param name="baseName">The optional base name for the files. Used for detecting special match patterns.</param>
    /// <param name="deleteOriginal">Indicates whether to delete the original files after processing.</param>
    internal static void Run(string path, string category, Matcher matcher, string? baseName = null, bool deleteOriginal = false)
    {
        var files = GetFiles(path);
        Run(files, category, matcher, baseName, deleteOriginal);
    }

    private static List<string> GetFiles(string path)
    {
        if (File.Exists(path))
            return [path];

        if (Directory.Exists(path))
            return [.. Directory.GetFiles(path, "*", SearchOption.AllDirectories)];

        return [];
    }
}