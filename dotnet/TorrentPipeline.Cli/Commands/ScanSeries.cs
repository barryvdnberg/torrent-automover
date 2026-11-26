namespace TorrentPipeline.Cli.Commands;

using Microsoft.Extensions.Configuration;
using TorrentPipeline.Core.Log;
using TorrentPipeline.Core.Transfer;
using TorrentPipeline.Core.Pipeline;
using TorrentPipeline.Core.Transfer.Sftp;
using TorrentPipeline.Core.Log.ConsoleInstances;
using TorrentPipeline.Core.Transfer.Printers.Factory;
public class Scan : CliCommand
{
    public static void Start(string[] args)
    {
        Scan scan = new();
        scan.Run(args);
    }

    protected override void Run(string[] args)
    {
        try
        {
            ValidateArguments(args);
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"Argument error: {ex.Message}");
            return;
        }

        CreateConfig();

        TransferLogger.Info("Scanning series folder for episodes to upload...");

        try
        {
            ScanSeries.Scan();
        }
        catch (Exception ex)
        {
            TransferLogger.Fatal($"An error occured during scanning: {ex.Message}");
        }
    }

    protected override void CreateConfig()
    {
        var logConfig = Configuration.GetSection("Log").Get<LogConfig>() ?? throw new InvalidOperationException("Log configuration is missing or invalid.");
        LogConfig.Initialize(logConfig);

        var pipelineConfig = Configuration.GetSection("Pipeline").Get<PipelineConfig>() ?? throw new InvalidOperationException("Transfer configuration is missing or invalid.");
        PipelineConfig.Initialize(pipelineConfig);

        var config = Configuration.GetSection("Sftp").Get<SftpConfig>() ?? throw new InvalidOperationException("SFTP configuration is missing or invalid.");
        SftpConfig.Initialize(config);
    }

    protected override void ValidateArguments(string[] args)
    {
        if (args.Length > 2 || args.Length < 1)
        {
            throw new ArgumentException("Scan-series only takes 1 argument: console log level (optional)");
        }

        if (args.Length == 2)
        {
            if (args[1] == "no-console")
            {
                // completly disables all logging to the console, doesn't prevent logging to file
                ConsoleInstance.Instance = new EmptyConsoleInstance();
            }
            else if (args[1] == "cron")
            {
                // only shows direct printing lines that can be printed in a text file. 
                // So no progress bars and dynamic updates.
                PrintingManager.StandardPrinter = PrintingManagerType.Static;
            }
            else if (Enum.TryParse(args[1], true, out LogLevel logLevel))
            {
                TransferLogger.SetConsoleLoggerLevel(logLevel);
            }
            else
            {
                throw new ArgumentException($"Invalid log level provided: {args[1]}.");
            }
        }
    }
}