namespace TorrentPipeline.Cli.Commands;

using TorrentPipeline.Core.Pipeline;
using TorrentPipeline.Core.Log;
using Microsoft.Extensions.Configuration;

public class CheckFailed : CliCommand
{
    public static void Start(string[] args)
    {
        CheckFailed checkFailed = new();
        checkFailed.Run(args);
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

        PipeLogger.Instance.SetProcessLoggerPath("failed");

        PipeLogger.Info($"PROCESSING failed files");

        try
        {
            if (args.Length == 1)
            {
                FailedProcessor.Process(args[0]);
            }
            else
            {
                FailedProcessor.Process();
            }
        }
        catch (Exception ex)
        {
            PipeLogger.Fatal($"An error occured during processing: {ex.Message}");
        }
    }

    protected override void CreateConfig()
    {
        var logConfig = Configuration.GetSection("Log").Get<LogConfig>() ?? throw new InvalidOperationException("Log configuration is missing or invalid.");
        LogConfig.Initialize(logConfig);

        var pipelineConfig = Configuration.GetSection("Pipeline").Get<PipelineConfig>() ?? throw new InvalidOperationException("Pipeline configuration is missing or invalid.");
        PipelineConfig.Initialize(pipelineConfig);
    }

    protected override void ValidateArguments(string[] args)
    {
        if (args.Length > 1)
        {
            throw new ArgumentException("CheckFailed only allows one optional argument: pattern");
        }
    }
}