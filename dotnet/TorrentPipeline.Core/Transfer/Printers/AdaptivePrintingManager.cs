namespace TorrentPipeline.Core.Transfer.Printers;
using EventHandlers;
using Utils;
using Interfaces;
using System.Text.RegularExpressions;
using Log;
using Log.ConsoleInstances;
using Log.ConsoleInstances.Utils;

internal class AdaptivePrintingManager : IPrintingManager
{
    private readonly Sftp.SftpMover _sftpMover;
    internal AdaptivePrintingManager(Sftp.SftpMover sftpMover, TransferInfo transferInfo)
    {
        _sftpMover = sftpMover;
        
        ConsoleInstance.Instance = new PinningConsoleInstance();

        SubscribeToEvents();

        RenderOverallProgress(transferInfo);
    }

    private void SubscribeToEvents()
    {
        _sftpMover.UploadStarted += UploadStartedHandler;
        _sftpMover.UploadProgressChanged += UploadProgressChangedHandler;
        _sftpMover.UploadCompleted += UploadCompletedHandler;

        TransferInfo.TransferInfoChanged += TransferInfoChangedHandler;
    }

    private void UnsubscribeFromEvents()
    {
        _sftpMover.UploadStarted -= UploadStartedHandler;
        _sftpMover.UploadProgressChanged -= UploadProgressChangedHandler;
        _sftpMover.UploadCompleted -= UploadCompletedHandler;

        TransferInfo.TransferInfoChanged -= TransferInfoChangedHandler;
    }

    private void UploadStartedHandler(object? sender, UploadEventArgs e)
    {
        try
        {
            if (_overallProgressReserver == null)
            {
                CreateOverallProgressCallback();
            }

            CreateFileProgressCallback();

            _lastFileProgressBucket = -1;

            RenderFileProgress(0, e.FullName);
        }
        catch (Exception ex)
        {
            UnsubscribeFromEvents();
            WriteLine(new ConsoleLine("Error handling UploadStarted event: {0}; Aborting further progress updates.", ex.Message));
        }
    }

    private void UploadProgressChangedHandler(object? sender, UploadProgressChangedEventArgs e)
    {
        try
        {
            RenderFileProgress(e.Percentage, e.FullName);
        }
        catch (Exception ex)
        {
            UnsubscribeFromEvents();
            WriteLine(new ConsoleLine("Error rendering file progress: {0}; Aborting further progress updates.", ex.Message));
        }
    }

    private void UploadCompletedHandler(object? sender, UploadEventArgs e)
    {
        try
        {
            if (_fileProgressReserver != null)
            {
                PinningConsoleInstance.Release(_fileProgressReserver);
            }
            
            var regex = new Regex(Regex.Escape(">"));
            string message = regex.Replace(_lastFileProgressLine, "=", 1); // first occurence only
            ConsoleInstance.WithColor(ConsoleColor.Green, () => WriteLine(message));
        }
        catch (Exception ex)
        {
            UnsubscribeFromEvents();
            WriteLine(new ConsoleLine("Error handling UploadCompleted event: {0}; Aborting further progress updates.", ex.Message));
        }

    }

    private void TransferInfoChangedHandler(object? sender, TransferInfoChangedEventArgs e)
    {
        try
        {
            RenderOverallProgress(e.TransferInfo);
        }
        catch (Exception ex)
        {
            UnsubscribeFromEvents();
            WriteLine(new ConsoleLine("Error rendering overall progress: {0}; Aborting further progress updates.", ex.Message));
        }
    }

    private string _lastOverallProgressLine = string.Empty;
    private PinnedLine? _overallProgressReserver;
    private void CreateOverallProgressCallback()
    {
        void callback (PinningConsoleInstance console)
        {
            console.WithColor(ConsoleColor.Cyan, () =>
            {
                console.WritePinned(_lastOverallProgressLine);
            });
        }

        _overallProgressReserver = PinningConsoleInstance.ReserveBottom(callback);
    }

    private ConsoleLine _lastFileProgressLine = new(string.Empty);
    private PinnedLine? _fileProgressReserver;
    private void CreateFileProgressCallback()
    {
        void callback (PinningConsoleInstance console)
        {
            console.WithColor(ConsoleColor.DarkCyan, () =>
            {
                console.WritePinned(_lastFileProgressLine);
            });
        }

        _fileProgressReserver = PinningConsoleInstance.ReserveTop(callback);
    }

    private int _lastFileProgressBucket = -1;

    public void RenderFileProgress(int percent, string currentFile)
    {
        if (!ProgressBarFormatter.ShouldRenderFileProgress(percent, _lastFileProgressBucket, out int bucket))
        {
            return;
        }
        
        string progressBar = ProgressBarFormatter.BuildFileProgressBar(percent);
        string prefix = $"Current File {percent, 3}%  [{progressBar}]";

        _lastFileProgressBucket = bucket;

        _lastFileProgressLine = new ConsoleLine("Current File {0, 3}% [{1}] {2}", percent, progressBar, currentFile);
        // _lastFileProgressLine = new ConsoleString(currentFile).Prefix(prefix);
        PinningConsoleInstance.Render();
    }

    public void RenderOverallProgress(TransferInfo transfer)
    {
        if (transfer.FileCount <= 0)
        {
            _lastOverallProgressLine = "Transfer Progress: No files to upload.";
            return;
        }

        double percent = transfer.TotalProgressPercentage;

        int filled = Math.Min(24, (int)Math.Round(percent / 100 * 24));

        string bar = new string('#', filled) + new string('-', 24 - filled);

        var line = $"Transfer Progress [{bar}] {(int)percent,3}% ({transfer.Uploaded}/{transfer.FileCount}) {transfer.TotalProgress} {transfer.TransferSpeedFormatted} ok:{transfer.Uploaded} fail:{transfer.Failed} deleted:{transfer.Deleted}";
        if (_lastOverallProgressLine == line)
        {
            return;
        }
        _lastOverallProgressLine = line;

        PinningConsoleInstance.Render();
    }

    public void WriteLine(ConsoleLine message)
    {
        ConsoleInstance.WriteLine(message);
    }

    public void Dispose()
    {
        if (_fileProgressReserver != null)
        {
            PinningConsoleInstance.Release(_fileProgressReserver);
        }

        if (_overallProgressReserver != null)
        {
            PinningConsoleInstance.Release(_overallProgressReserver);
        }

        // Reset the console output instance to the default
        // This is better as we don't need any pinning anymore and this could only cause issues if we don't reset it.
        ConsoleInstance.Instance = new SystemConsoleInstance();   
    }

    private static PinningConsoleInstance PinningConsoleInstance => ConsoleInstance.Instance as PinningConsoleInstance ?? throw new InvalidOperationException("ConsoleOutput.Instance must be a PinningConsoleOutput.");
}