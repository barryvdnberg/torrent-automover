using TorrentPipeline.Cli.Commands;

var command = args.Length > 0 ? args[0] : "";

switch (command)
{
    case "process":
        Process.Start(args);
        break;

    case "scan-series":
        Scan.Start(args);
        break;

    case "test-pattern":
        TestPattern.Start(args);
        break;

    case "check-failed":
        CheckFailed.Start(args);
        break;

    default:
        Console.WriteLine($"Unknown command '{command}'. Available: process, scan-series, test-pattern");
        break;
}