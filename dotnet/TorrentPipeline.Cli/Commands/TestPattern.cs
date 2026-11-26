namespace TorrentPipeline.Cli.Commands;

using TorrentPipeline.Core.Pipeline;
using TorrentPipeline.Core.Log;
using Microsoft.Extensions.Configuration;

public class TestPattern : CliCommand
{
    public static void Start(string[] args)
    {
        TestPattern testPattern = new();
        testPattern.Run(args);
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
        
        Console.WriteLine($"Testing pattern matching for: {args[1]}");
        // we don't want to log anything for this test, so setting it to fatal would effectively suppress all logs.
        // And if it does log something, it would be a fatal error, which is appropriate for a test.
        PipeLogger.SetProcessLoggerLevel(LogLevel.Fatal);
        PipeLogger.SetGlobalLoggerLevel(LogLevel.Fatal);
        Print(args[1]);
        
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
        if (args.Length < 2)
        {
            throw new ArgumentException("Test-pattern requires 1 argument: filename");
        }
    }
    private static void Print(string fileName)
    {
        var result = EpisodeRenamer.Test(fileName);

        if (result is null)
        {
            Console.WriteLine($"NO MATCH");
            Console.WriteLine($"  Input    : {fileName}");
            return;
        }

        Console.WriteLine($"MATCH");
        Console.WriteLine($"  Input      : {fileName}");
        Console.WriteLine($"  Provider   : {result.Provider}");
        Console.WriteLine($"  Series     : {result.Series}");
        Console.WriteLine($"  Season     : {result.Season}");
        Console.WriteLine($"  Episode    : {result.Episode}");
        Console.WriteLine($"  Output     : [{result.Provider}] {result.Series} S{result.Season}E{result.Episode}");
    }
}

