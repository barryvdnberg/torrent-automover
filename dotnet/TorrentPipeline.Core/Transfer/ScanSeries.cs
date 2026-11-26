namespace TorrentPipeline.Core.Transfer;

using TorrentPipeline.Core.Pipeline;

using Logger = TransferLogger;

public class ScanSeries
{
    public static void Scan()
    {
        var basePath = Path.Combine(PipelineConfig.Current.CompletedPath, "series");

        string[] episodes = [..Directory.GetFiles(basePath, "*", SearchOption.AllDirectories)
            .Where(file => !file.EndsWith(".part", StringComparison.OrdinalIgnoreCase))
        ];

        SftpFileDispatcher.Dispatch(episodes, basePath);
        
        RemoveClearedFolders(basePath);
    }

    private static void RemoveClearedFolders(string basePath)
    {
        foreach (string directory in Directory.GetDirectories(basePath))
        {
            RemoveEmptyDirectories(directory, out bool success);

            if (!success) continue;

            Logger.Debug($"Removed empty directory: {directory}");
        }
    }

    private static void RemoveEmptyDirectories(string basePath, out bool success)
    {
        success = false;
        string[] directories = Directory.GetDirectories(basePath);

        foreach (string dir in directories)
        {
            RemoveEmptyDirectories(dir, out bool _);
        }

        if (Directory.GetFiles(basePath).Length == 0 && Directory.GetDirectories(basePath).Length == 0)
        {
            try
            {
                Directory.Delete(basePath);
                success = true;
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to delete empty directory {basePath}: {ex.Message}");
            }
        }
    }
    
    

}