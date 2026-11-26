namespace TorrentPipeline.Core.Transfer;

using EventHandlers;
using System.Diagnostics;
using Logger = TransferLogger;

public class TransferInfo
{
    private readonly Queue<KeyValuePair<string, FileInfo>> _files = new();
    private static readonly TimeSpan NotificationInterval = TimeSpan.FromMilliseconds(200);
    private readonly Stopwatch _notificationClock = new();
    private readonly Stopwatch _speedClock = new();
    private long _speedSampleBytes;
    private bool _notificationPending;

    public TransferInfo(string[] files, long totalSize, Sftp.SftpMover sftpMover)
    {
        void OnFirstUploadStarted(object? sender, UploadEventArgs e)
        {
            _speedClock.Start();
            sftpMover.UploadStarted -= OnFirstUploadStarted;
        }

        sftpMover.UploadStarted += OnFirstUploadStarted;

        sftpMover.UploadProgressChanged += (_, e) =>
        {
            TotalUploaded += Math.Max(0, e.Uploaded - CurrentFileUploadedSize);
            UpdateTransferSpeed();
            CurrentFileUploadedSize = e.Uploaded;
        };

        // all dispatched files will at some point trigger either UploadCompleted or UploadFailed events
        sftpMover.UploadCompleted += (_, e) =>
        {
            _preventTransferInfoChanged = true;
            ClearCurrentFile();
            PreviousFilesUploadedSize += e.TotalBytes;
            _preventTransferInfoChanged = false;
            Uploaded++;
        };
        sftpMover.UploadFailed += (_, _) =>
        {
            _preventTransferInfoChanged = true;
            TotalSize -= CurrentFile?.Value.Length ?? 0;
            ClearCurrentFile();
            _preventTransferInfoChanged = false;
            Failed++;
        };

        sftpMover.FileDeleted += (_, _) => 
        {
            Deleted++;
        };
        _current = this;
        FileCount = files.Length;


        foreach (string file in files)
        {
            // check if the FileInfo can be retrieved otherwise we can skip it
            try
            {
                FileInfo fileInfo = new(file);
                _files.Enqueue(new KeyValuePair<string, FileInfo>(file, fileInfo));
            }
            catch
            {
                Logger.Warn($"Failed to retrieve FileInfo for file: {file}; skipping this file.");
                // we shouldn't add them at all
                // _files.Enqueue(new KeyValuePair<string, FileInfo?>(file, null));
            }
        }

        TotalSize = totalSize;
    }

    public IReadOnlyCollection<KeyValuePair<string, FileInfo>> Files => [.. _files];
    public int RemainingFileCount => _files.Count;
    public KeyValuePair<string, FileInfo>? CurrentFile { get; private set; }

    /// <summary>
    /// Dequeues the next file and marks it as current. Returns false when the queue is empty.
    /// Call ClearCurrentFile after processing the returned file, even if processing fails.
    /// </summary>
    public bool TryTakeNextFile(out KeyValuePair<string, FileInfo> file)
    {
        if (CurrentFile.HasValue)
        {
            throw new InvalidOperationException("A file is already being uploaded.");
        }

        if (!_files.TryDequeue(out file))
        {
            return false;
        }

        CurrentFile = file;
        CurrentFileUploadedSize = 0;
        return true;
    }

    /// <summary>Clears the active file without changing success or failure counters.</summary>
    public void ClearCurrentFile()
    {
        CurrentFile = null;
        CurrentFileUploadedSize = 0;
    }

    private static TransferInfo? _current;
    public static TransferInfo Current => _current ?? throw new InvalidOperationException("TransferInfo has not been initialized. Please create an instance of TransferInfo before accessing Current.");
    public static event EventHandler<TransferInfoChangedEventArgs>? TransferInfoChanged;

    private long _currentFileUploadedSize = 0;
    public long CurrentFileUploadedSize
    {
        get => _currentFileUploadedSize;
        internal set
        {
            _currentFileUploadedSize = value;
            UpdateProgress();
        }
    }

    private long _previousFilesUploadedSize = 0;
    public long PreviousFilesUploadedSize
    {
        get => _previousFilesUploadedSize;
        internal set
        {
            _previousFilesUploadedSize = value;
            UpdateProgress();
        }
    }

    private int _fileCount;
    public int FileCount
    {
        get => _fileCount;
        internal set
        {
            _fileCount = value;
            CallTransferInfoChanged();
        }
    }
    
    private int _uploaded = 0;
    public int Uploaded
    {
        get => _uploaded;
        internal set
        {
            _uploaded = value;
            CallTransferInfoChanged();
        }
    }

    private int _failed = 0;
    public int Failed
    {
        get => _failed;
        internal set
        {
            _failed = value;
            CallTransferInfoChanged();
        }
    }
    private int _deleted = 0;
    public int Deleted
    {
        get => _deleted;
        internal set
        {
            _deleted = value;
            CallTransferInfoChanged();
        }
    }

    public double TotalProgressPercentage {get; internal set;} = 0;
    public double CurrentFileProgressPercentage {get; internal set; } = 0;
    private void UpdateProgress()
    {
        if (TotalSize > 0)
        {
            TotalProgressPercentage = Math.Clamp(((double)UploadedSize) * 100 / TotalSize, 0, 100);
            if (CurrentFile.HasValue)
            {
                CurrentFileProgressPercentage = Math.Clamp((double)CurrentFileUploadedSize * 100 / CurrentFileSize, 0, 100);
            }
        }
        else
        {
            TotalProgressPercentage = 0;
            CurrentFileProgressPercentage = 0;
        }

        CallTransferInfoChanged();
    }

    public long CurrentFileSize => CurrentFile?.Value.Length ?? 0;
    public string CurrentFileSizeFormatted => FormatBytes(CurrentFileSize);
    public string CurrentFileUploadedSizeFormatted => FormatBytes(CurrentFileUploadedSize);
    public string CurrentFileProgress => $"({CurrentFileUploadedSizeFormatted}/{CurrentFileSizeFormatted})";

    public long TotalSize { get; internal set; } = 0;
    public long UploadedSize => CurrentFileUploadedSize + PreviousFilesUploadedSize;
    public string TotalSizeFormatted => FormatBytes(TotalSize);
    public string UploadedSizeFormatted => FormatBytes(UploadedSize);
    public string TotalProgress => $"({UploadedSizeFormatted}/{TotalSizeFormatted})";


    /// <summary>Total bytes reported by upload progress, including bytes from failed attempts.</summary>
    public long TotalUploaded { get; private set; }

    /// <summary>Average upload speed over the latest sample of at least 200 ms, spanning files.</summary>
    public double TransferSpeedBytesPerSecond { get; private set; }
    public string TransferSpeedFormatted => $"{FormatBytes(TransferSpeedBytesPerSecond)}/s";

    private void UpdateTransferSpeed()
    {
        TimeSpan elapsed = _speedClock.Elapsed;
        if (elapsed < NotificationInterval)
        {
            return;
        }

        TransferSpeedBytesPerSecond = (TotalUploaded - _speedSampleBytes) / elapsed.TotalSeconds;
        _speedSampleBytes = TotalUploaded;
        _speedClock.Restart();
    }


    private static string FormatBytes(double bytes)
    {
        // use only traditional binary prefixes (KiB, MiB, GiB, etc.) for clarity
        string[] sizes = ["B", "KiB", "MiB", "GiB", "TiB"];
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }

        return $"{len:0.##} {sizes[order]}";
    }


    private bool _preventTransferInfoChanged = false;


    private void CallTransferInfoChanged()
    {
        if (_preventTransferInfoChanged)
        {
            return;
        }

        _notificationPending = true;
        if (_notificationClock.IsRunning && _notificationClock.Elapsed < NotificationInterval)
        {
            return;
        }

        _notificationPending = false;
        _notificationClock.Restart();
        TransferInfoChanged?.Invoke(null, new TransferInfoChangedEventArgs(this));
    }

    /// <summary>
    /// Delivers the latest pending state on the calling thread, waiting up to 200 ms
    /// to respect the notification limit. Call before disposing the printer.
    /// </summary>
    public void FlushPendingChanges()
    {
        if (_preventTransferInfoChanged || !_notificationPending)
        {
            return;
        }

        while (_notificationClock.IsRunning && _notificationClock.Elapsed < NotificationInterval)
        {
            TimeSpan remaining = NotificationInterval - _notificationClock.Elapsed;
            Thread.Sleep(Math.Max(1, (int)Math.Ceiling(remaining.TotalMilliseconds)));
        }

        CallTransferInfoChanged();
    }
}
