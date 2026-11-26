namespace TorrentPipeline.Core.Pipeline;

using TorrentPipeline.Core.Log;

public class PipeLogger : Logger<PipeLogger>
{
    private PipeLogger(): base() {}
    protected static readonly SemaphoreSlim _processLoggerSemaphore = new(1, 1);

    public override string LogBase {get; protected set; } = LogConfig.Current.LogPath;
    public override string GlobalLogFileName { get; protected set; } = "pipeline.log";

    public string? ProcessLoggerPath { get; private set; } = string.Empty;

    public LogLevel ProcessLoggerLevel { get; private set; } = LogLevel.Debug;

    public static void SetProcessLoggerLevel(LogLevel level)
    {
        Instance.ProcessLoggerLevel = level;
    }

    public void SetProcessLoggerPath(string name)
    {
        DateTime now = DateTime.UtcNow;
        string year = now.Year.ToString();
        string month = now.Month.ToString("D2");
        string day = now.Day.ToString("D2");

        string logdir = Path.Combine(LogBase, year, month, day);
        Directory.CreateDirectory(logdir);

        ProcessLoggerPath = Path.Combine(logdir, $"{SessionKey}-{name}.log");
    }

    protected override void LogInternal(string message, LogLevel level, string loggerLevelName)
    {
        base.LogInternal(message, level, loggerLevelName);

        if (level >= ProcessLoggerLevel && ProcessLoggerPath is not null)
        {
            string formattedMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{loggerLevelName}] {message}";
            WriteLog(formattedMessage, _processLoggerSemaphore, ProcessLoggerPath);
        }
    }
}