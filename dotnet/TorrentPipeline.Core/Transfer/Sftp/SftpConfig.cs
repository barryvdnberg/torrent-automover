namespace TorrentPipeline.Core.Transfer.Sftp;

public class SftpConfig
{
    public static SftpConfig Current { get; private set; } = new();

    public static void Initialize(SftpConfig config)
    {
        Current = config;
    }

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 2222;
    public string Username { get; set; } = string.Empty;
    public string PrivateKeyPath { get; set; } = string.Empty;
    public string Passphrase { get; set; } = string.Empty;
    public string RemoteBasePath { get; set; } = string.Empty;
    public bool ReplaceOtherProviderCopies { get; set; } = true;
}