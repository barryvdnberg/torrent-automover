namespace TorrentPipeline.Core.Transfer;

using TorrentPipeline.Core.Log;

public class TransferLogger : Logger<TransferLogger>
{
    private TransferLogger(): base()
    {
        ConsoleLoggerLevel = LogLevel.Info;
        GlobalLoggerLevel = LogLevel.Debug;
    }

    public override string LogBase {get; protected set; } = LogConfig.Current.LogPath;
    public override string GlobalLogFileName { get; protected set; } = "transfer.log";
}