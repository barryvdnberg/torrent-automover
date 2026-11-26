namespace TorrentPipeline.Core.Transfer.Sftp;
using Renci.SshNet;
using Logger = TransferLogger;

internal sealed class SftpConnector : IDisposable
{
    private readonly SftpConfig _config;
    internal SftpClient Client { get; init; }

    internal SftpConnector(SftpConfig config)
    {
        _config = config;
        Client = CreateClient();
    }

    internal void Connect()
    {
        Client.Connect();
        Logger.Debug("Connected to SFTP server {0}:{1} as user {2}", _config.Host, _config.Port, _config.Username);
    }
    internal void Disconnect()
    {
        if (Client.IsConnected)
        {
            Client.Disconnect();
            Logger.Debug("Disconnected from SFTP server {0}:{1}", _config.Host, _config.Port);
        }
    }
    public void Dispose()
    {
        Disconnect();
        Client.Dispose();
    }

    private SftpClient CreateClient()
    {
        var keyPath = ExpandPath(_config.PrivateKeyPath);

        Logger.Debug($"Using SFTP private key path: {keyPath}");

        PrivateKeyFile keyFile = string.IsNullOrWhiteSpace(_config.Passphrase)
            ? new PrivateKeyFile(keyPath)
            : new PrivateKeyFile(keyPath, _config.Passphrase);

        PrivateKeyFile[] keyFiles = [keyFile];

        return new SftpClient(_config.Host, _config.Port, _config.Username, keyFiles);
    }

    private static string ExpandPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        if (path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal))
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path[2..]);
        }

        return Environment.ExpandEnvironmentVariables(path);
    }
}