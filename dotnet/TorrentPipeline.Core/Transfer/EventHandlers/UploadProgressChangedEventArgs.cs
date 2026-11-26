namespace TorrentPipeline.Core.Transfer.EventHandlers;

public sealed class UploadProgressChangedEventArgs(long uploaded, FileInfo fileInfo, string remotePath) : UploadEventArgs(fileInfo, remotePath)
{
    public UploadProgressChangedEventArgs(long uploaded, UploadEventArgs uploadEventArgs) : this(uploaded, uploadEventArgs.FileInfo, uploadEventArgs.RemotePath)
    {
    }
    
    public long Uploaded { get; } = uploaded;
    public int Percentage => TotalBytes == 0 ? 100 : (int)(Uploaded * 100 / TotalBytes);
}
