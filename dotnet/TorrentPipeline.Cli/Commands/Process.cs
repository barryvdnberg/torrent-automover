namespace TorrentPipeline.Cli.Commands;

using TorrentPipeline.Core.Pipeline;
using TorrentPipeline.Core.Log;
using Microsoft.Extensions.Configuration;

public class Process : CliCommand
{
    public static void Start(string[] args)
    {
        Process process = new();
        process.Run(args);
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

        PipeLogger.Instance.SetProcessLoggerPath(args[2]);

        PipeLogger.Info($"PROCESSING \"{args[2]}\" hash=\"{args[1]}\"");

        try
        {
            TorrentProcessor.Process(args[1], args[2], args[3], false);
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
        if (args.Length < 4)
        {
            throw new ArgumentException("Process requires 3 arguments: hash name path");
        }
    }
}