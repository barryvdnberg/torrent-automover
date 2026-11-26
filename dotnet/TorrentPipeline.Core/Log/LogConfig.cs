namespace TorrentPipeline.Core.Log;

public class LogConfig
{
    public static LogConfig Current { get; private set; } = new();

    public static void Initialize(LogConfig config)
    {
        Current = config;
    }

    public string LogPath { get; set; } = string.Empty;
}
