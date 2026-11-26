namespace TorrentPipeline.Core.Transfer.Sftp;

using Renci.SshNet;
using Renci.SshNet.Common;
using Logger = TransferLogger;
using EventHandlers;
/// <summary>
/// SftpMover is responsible for moving files to a remote SFTP server using the provided SftpConfig.
/// </summary>
/// <param name="transferInfo">The transfer info object to track upload progress.</param>
public sealed class SftpMover
{
    public event EventHandler<UploadProgressChangedEventArgs>? UploadProgressChanged;
    public event EventHandler<UploadEventArgs>? UploadProgressCompleted;
    public event EventHandler<UploadEventArgs>? UploadStarted;
    public event EventHandler<UploadEventArgs>? UploadCompleted;
    public event EventHandler<UploadEventArgs>? UploadVerified;
    public event EventHandler<UploadFailedEventArgs>? UploadFailed;
    public event EventHandler<FileDeletedEventArgs>? FileDeleted;
    
    private readonly SftpClient _client;


    internal SftpMover(SftpClient client)
    {
        _client = client;

        UploadCompleted += (_, e) =>
        {
            Logger.Debug("Successfully uploaded {0} to {1}", e.FullName, e.RemotePath);
        };
        UploadFailed += (_, e) =>
        {
            Logger.Error("Upload failed for {0}: {1}", e.FullName, e.Exception.Message);
        };
        UploadStarted += (_, e) =>
        {
            Logger.Info("Starting upload for {0}", e.FileName);
        };
        UploadProgressCompleted += (_, e) =>
        {
            // here it is fine to invoke UploadProgressChanged as we always want to trigger this before the UploadCompleted event subscribers.
            // UploadProgressChanged?.Invoke(null, new UploadProgressChangedEventArgs(e.TotalBytes, e));
            Logger.Debug("Upload progress completed for {0}", e.FileName);
        };
        UploadVerified += (_, e) =>
        {
            Logger.Debug("Upload verification succeeded (size match: {0} bytes)", e.TotalBytes);
        };
    }

    internal void UploadFile(string localPath, string remotePath, FileInfo? currentFile)
    {
        if (currentFile == null)
        {
            Logger.Error("File info for {0} could not be retrieved.", localPath);
            return;
        }
        try
        { 
            NormalizeAndVerifyPath(ref remotePath);
        }
        catch (ArgumentException ex)
        {
            Logger.Error("Invalid path for file {0}: {1}", localPath, ex.Message);
            return;
        }
        catch (Exception ex)
        {
            Logger.Error("Error preparing to upload file {0}: {1}", localPath, ex.Message);
            return;
        }

        try
        {
            // `.part` To make sure the server doesn't see it as a complete file until the upload is finished
            var remoteTempPath = remotePath + ".part";

            var lastSlashIndex = remotePath.LastIndexOf('/');
            var fullRemoteDir = lastSlashIndex > 0
                ? remotePath[..lastSlashIndex]
                : "/";

            EnsureRemoteDirectory(_client, fullRemoteDir);
            string[] olderCopies = SftpConfig.Current.ReplaceOtherProviderCopies
                ? FindAlternateProviderCopies(fullRemoteDir, remotePath[(lastSlashIndex + 1)..])
                : [];

            using (var fileStream = File.OpenRead(localPath))
            {
                UploadStarted?.Invoke(null, new UploadEventArgs(currentFile, remotePath));
                UploadProgressChanged?.Invoke(null, new UploadProgressChangedEventArgs(0, currentFile, remotePath));

                _client.UploadFile(fileStream, remoteTempPath, true, uploaded =>
                {
                    UploadProgressChanged?.Invoke(null, new UploadProgressChangedEventArgs((long)uploaded, currentFile, remotePath));
                });

                UploadProgressChanged?.Invoke(null, new UploadProgressChangedEventArgs(currentFile.Length, currentFile, remotePath));
                UploadProgressCompleted?.Invoke(null, new UploadEventArgs(currentFile, remotePath));
            }

            VerifyTransferSize(_client, currentFile, remoteTempPath);

            AtomicRename(_client, remoteTempPath, remotePath);
            RemoveAlternateProviderCopies(olderCopies);
            
            UploadCompleted?.Invoke(null, new UploadEventArgs(currentFile, remotePath));

            RemoveLocalFile(localPath);
        }
        catch (Exception ex)
        {
            UploadFailed?.Invoke(null, new UploadFailedEventArgs(currentFile, remotePath, ex));
        }
    }

    

    private string[] FindAlternateProviderCopies(string directory, string fileName)
    {
        var providerEnd = FindProviderTagEnd(fileName);
        if (providerEnd < 0)
        {
            return [];
        }

        return _client.ListDirectory(directory)
            .Where(file => file.IsRegularFile && HasDifferentProvider(file.Name, fileName, providerEnd))
            .Select(file => file.FullName)
            .ToArray();
    }

    private static bool HasDifferentProvider(string candidate, string fileName, int providerEnd)
    {
        var candidateProviderEnd = FindProviderTagEnd(candidate);
        return candidateProviderEnd >= 0
            && candidate.AsSpan(candidateProviderEnd + 2).SequenceEqual(fileName.AsSpan(providerEnd + 2))
            && !candidate.AsSpan(1, candidateProviderEnd - 1)
                .Equals(fileName.AsSpan(1, providerEnd - 1), StringComparison.OrdinalIgnoreCase);
    }

    private static int FindProviderTagEnd(string fileName)
    {
        var end = fileName.IndexOf(']');
        return fileName.StartsWith('[') && end > 1 && end + 2 < fileName.Length && fileName[end + 1] == ' '
            ? end
            : -1;
    }

    private void RemoveAlternateProviderCopies(string[] olderCopies)
    {
        foreach (var path in olderCopies)
        {
            try
            {
                _client.DeleteFile(path);
                Logger.Info("Removed previous provider copy {0}", path);
            }
            catch (SftpPathNotFoundException)
            {
                // The copy was already removed after the directory was listed.
            }
        }
    }

    private void RemoveLocalFile(string filePath)
    {
        try
        {
            File.Delete(filePath);
            Logger.Debug("Deleted local file {0} from disk", filePath);
            FileDeleted?.Invoke(null, new FileDeletedEventArgs(filePath));
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to delete local file {0}: {1}", filePath, ex.Message);
        }
    }


    private static string NormalizeAndVerifyPath(ref string path)
    {
        path = path
            .Replace("\\", "/")
            .TrimEnd('/');

        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Remote final path cannot be empty.", nameof(path));
        }

        if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            throw new ArgumentException($"Path contains invalid characters: {path}", nameof(path));
        }

        return path;
    }

    /// <summary>
    /// Verifies that the size of the uploaded file on the SFTP server matches the local file size.
    /// </summary>
    /// <param name="client">The SFTP client used for the transfer.</param>
    /// <param name="localFile">The local file information.</param>
    /// <param name="remotePath">The temporary path of the uploaded file on the SFTP server.</param>
    /// <exception cref="Exception">Thrown if the uploaded file size does not match the local file size.</exception>
    private void VerifyTransferSize(SftpClient client, FileInfo localFile, string remotePath)
    {
        var remoteSize = client.GetAttributes(remotePath).Size;

        if (localFile.Length != remoteSize)
        {
            try
            {
                client.DeleteFile(remotePath);
            }
            catch (Exception ex)
            {
                Logger.Error("Failed to delete {0} after size mismatch: {1}", remotePath, ex.Message);
            }

            throw new Exception("Upload verification failed (size mismatch)");
        }

        UploadVerified?.Invoke(null, new UploadEventArgs(localFile, remotePath));
    }


    /// <summary>
    /// Performs an atomic rename of a file on the SFTP server. This ensures that the file is not partially visible during the rename operation.
    /// If the rename operation fails, an exception is thrown.
    /// </summary>
    /// <param name="client">The SFTP client used for the operation.</param>
    /// <param name="sourcePath">The current path of the file on the SFTP server.</param>
    /// <param name="destinationPath">The new path of the file on the SFTP server.</param>
    /// <exception cref="Exception"></exception>
    private static void AtomicRename(SftpClient client, string sourcePath, string destinationPath)
    {
        try
        {
            client.RenameFile(sourcePath, destinationPath, true);
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to rename {sourcePath} to {destinationPath}: {ex.Message}", ex);
        }

        Logger.Debug("Successfully renamed {0} to {1} on SFTP server.", sourcePath, destinationPath);
    }

    private static void EnsureRemoteDirectory(SftpClient client, string path)
    {
        path = path.Replace("\\", "/");

        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

        var current = "";

        foreach (var part in parts)
        {
            current += "/" + part;

            // never try to create system roots
            if (current == "/" || current == "/volume1")
            {
                continue;
            }

            if (!client.Exists(current))
            {
                try
                {
                    client.CreateDirectory(current);
                    Logger.Debug("Created remote directory: {0}", current);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Failed to create remote directory {current}: {ex.Message}", ex);
                }
            }
        }
    }
}