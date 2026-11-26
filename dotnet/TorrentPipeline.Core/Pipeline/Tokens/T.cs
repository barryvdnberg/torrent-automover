namespace TorrentPipeline.Core.Pipeline.Tokens;

using TorrentPipeline.Core.Pipeline.Node;

internal static class T
{
    internal static CaptureNode Provider()
        => new("provider", ".+?");

    internal static TextCaptureNode Series()
        => new("series", ".+?");

    internal static EpisodeNode Episode()
        => new("episode");

    internal static SequenceNode EpisodeEyy()
        => new([
            new LiteralNode("E"),
            new EpisodeNode("episode"),
        ]);

    internal static SeasonNode Season()
        => new("season");

    internal static SequenceNode SeasonOrdinal()
        => new([
            // same as Season()
            new SeasonNode("season"), 
            new RawNode(@"(?:st|nd|rd|th)[\s_]+season"),
        ]);

    internal static SequenceNode SeasonSxx()
        => new([
            new LiteralNode("S"),
            new SeasonNode("season"),
        ]);

    internal static RomanNode SeasonRoman()
        => new("season");
}
