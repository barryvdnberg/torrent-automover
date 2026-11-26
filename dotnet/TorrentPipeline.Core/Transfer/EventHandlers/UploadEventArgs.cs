namespace TorrentPipeline.Core.Transfer.EventHandlers;
using Sftp;

public class UploadEventArgs(FileInfo fileInfo, string remotePath) : EventArgs
{
    public FileInfo FileInfo { get; } = fileInfo;
    public long TotalBytes => FileInfo.Length;
    public string FileName => FileInfo.Name;
    public string FullName => FileInfo.FullName;
    public string RemotePath { get; } = remotePath;

}

