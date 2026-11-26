namespace TorrentPipeline.Core.Configuration;
using Log;

public static class JsonConfig
{
    public static string DirectoryPath { get; set; } = 
        LogConfig.Current.LogPath;

    public static string GetPath(string fileName)
        => Path.Combine(DirectoryPath, fileName);
}