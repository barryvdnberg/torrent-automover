// namespace TorrentPipeline.Core.Pipeline;
// using Matchers.Base;

// using Logger = PipeLogger;

// /// <summary>
// /// Retrieves files from a series torrent and dispatches them for renaming.
// /// </summary>
// internal static class TorrentDispatcher
// {
//     internal static void Run(string name, string category, string completePath)
//     {
//         var files = GetFiles(completePath);
//         Logger.Debug($"DISPATCH {files.Count} file(s) at \"{completePath}\"");
//         Dispatcher.Run(files, category, MatchingChain.BuildChain(), name);


//         // Matcher matcher = MatchingChain.BuildChain();
//         // foreach (var file in files)
//         // {
//         //     try
//         //     {
//         //         EpisodeRenamer.Process(file, category, name, matcher);
//         //     }
//         //     catch (Exception ex)
//         //     {
//         //         Logger.Error($"DISPATCH ERROR \"{Path.GetFileName(file)}\": {ex.Message}");
//         //     }
//         // }
//     }

//     private static List<string> GetFiles(string path)
//     {
//         if (File.Exists(path))
//             return [path];

//         if (Directory.Exists(path))
//             return [.. Directory.GetFiles(path, "*", SearchOption.AllDirectories)];

//         return [];
//     }
// }

