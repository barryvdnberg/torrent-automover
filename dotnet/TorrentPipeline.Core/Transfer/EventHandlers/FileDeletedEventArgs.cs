namespace TorrentPipeline.Core.Transfer.EventHandlers;

public class FileDeletedEventArgs(string filePath) : EventArgs
{
    public string FilePath { get; } = filePath;
    public string FileName => Path.GetFileName(FilePath);
}