namespace TorrentPipeline.Core.Pipeline;

public class PipelineConfig
{
    public static PipelineConfig Current { get; private set; } = new();

    public static void Initialize(PipelineConfig config)
    {
        Current = config;
    }

    public string LogPath { get; set; } = string.Empty;
    public string IncomingPath { get; set; } = string.Empty;
    public string ProcessingPath { get; set; } = string.Empty;
    public string CompletedPath { get; set; } = string.Empty;
    public string FailedPath { get; set; } = string.Empty;
}
