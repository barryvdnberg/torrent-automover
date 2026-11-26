namespace TorrentPipeline.Core.Transfer;
using Sftp;
using Printers.Factory;
using EventHandlers;
using Printers.Interfaces;
using Logger = TransferLogger;
using StateRegister;

public static class SftpFileDispatcher
{
    internal static void Dispatch(string[] files, string basePath)
    {
        int total = files.Length;

        long totalSize = files.Sum(file => new FileInfo(file).Length);

        if (total == 0)
        {
            Logger.Info("No files found to upload.");
            return;
        }

        using SftpConnector connector = new(SftpConfig.Current);
        SftpMover sftpMover = new(connector.Client);

        TransferInfo transferInfo = new(files, totalSize, sftpMover);

        sftpMover.UploadCompleted += OnUploadCompleted;

        using (IPrintingManager printingManager = PrintingManager.Create(sftpMover, transferInfo))
        {
            printingManager.WriteLine($"Found {transferInfo.FileCount} file(s) to upload. Total size: {transferInfo.TotalSize} bytes ({transferInfo.TotalSizeFormatted}). Starting upload process...");
            connector.Connect();
            
            while (transferInfo.TryTakeNextFile(out var fileEntry))
            {
                try
                {
                    string relativePath = Path.GetRelativePath(basePath, fileEntry.Key);
                    string remotePath = $"{SftpConfig.Current.RemoteBasePath}/{relativePath}";
                    sftpMover.UploadFile(fileEntry.Key, remotePath, fileEntry.Value);
                }
                finally
                {
                    transferInfo.ClearCurrentFile();
                }
            }
            transferInfo.FlushPendingChanges();
        }


        Logger.Info($"Upload process completed. {transferInfo.FileCount} files found, {transferInfo.Uploaded} files uploaded, {transferInfo.Failed} files failed, {transferInfo.Deleted} local files deleted.");
    }

    private static void OnUploadCompleted(object? sender, UploadEventArgs e)
    {
        StateRegister.SaveFileState(e.FileName, StateRegisterType.Transferred);
    }

}
