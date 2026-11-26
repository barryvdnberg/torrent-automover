namespace TorrentPipeline.Core.Transfer.EventHandlers;

public sealed class UploadFailedEventArgs(FileInfo fileInfo, string remotePath, Exception exception) : UploadEventArgs(fileInfo, remotePath)
{
    public Exception Exception { get; } = exception;
}
