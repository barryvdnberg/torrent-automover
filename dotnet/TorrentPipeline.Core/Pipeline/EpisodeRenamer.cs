namespace TorrentPipeline.Core.Pipeline;

using TorrentPipeline.Core.Pipeline.Matchers;
using TorrentPipeline.Core.Pipeline.Matchers.Base;
using Logger = PipeLogger;
using Mover = Mover.FileMover;
using StateRegister;

/// <summary>
/// Processes episode files by matching their names against a chain of matchers and renaming them accordingly.
/// </summary>
public static class EpisodeRenamer
{
    private static readonly Matcher Chain = BuildChain();

    // we should make an hook for after a match is created to renaming things like "Jojo - Stardust Crusaders" to simply "Jojo"
    public static event Action<MatchInfo>? AfterMatchCreated;

    internal static void Process(string filePath, string category, Matcher matcher, string? baseName = null)
    {
        string fileName = Path.GetFileName(filePath) ?? throw new Exception($"File name is not provided");
        
        Logger.Debug($"RENAMER processing \"{fileName}\"");

        MatchInfo? info = matcher.Match(fileName, baseName);

        if (info == null)
        {
            Logger.Error($"RENAMER could not match \"{fileName}\"");
            Mover.Copy(filePath, Path.Combine(PipelineConfig.Current.FailedPath, category, fileName), overwrite: true);
            // perhaps we can make something like a failed folder but as we don't know how to group them since they didn't match we skip it for now
            return;
        }
        
        Logger.Debug($"Match found... series: \"{info.Series}\" season: \"{info.Season}\" episode: \"{info.Episode}\" provider: \"{info.Provider}\"");

        AfterMatchCreated?.Invoke(info);

        Logger.Debug($"RENAMER matched \"{fileName}\" to \"{info.Series} S{info.Season}E{info.Episode}\" from \"{info.Provider}\"");

        string fileIdentifier = $"S{info.Season}E{info.Episode}";
        string ext = Path.GetExtension(filePath);
        string newFileName = $"[{info.Provider}] {info.Series} {fileIdentifier}{ext}";

        string seasonFolder = info.Season switch
        {
            "0" => "Specials",
            _ => $"Season {info.Season}"
        };

        string destination = Path.Combine(
            PipelineConfig.Current.CompletedPath,
            category,
            info.Series,
            seasonFolder,
            newFileName
        );

        Mover.Copy(filePath, destination, overwrite: true);

        Logger.Info($"RENAMER moved \"{fileName}\" to \"{destination}\"");
        StateRegister.SaveFileState(info.Series, int.Parse(info.Season), int.Parse(info.Episode), StateRegisterType.Completed);
        // StateRegister.SaveFileState(info.Series, fileIdentifier, StateRegisterType.Completed);

    }

    private static RomanMatcher BuildChain()
    {
        var first = new RomanMatcher();

        first.Then(new OrdinalMatcher())
            .Then(new SxxEyyMatcher())
            .Then(new JellyfinMatcher()) // after SxxEyyMatcher because it would match the ' - ' as part of the series name
            .Then(new SxxMatcher())
            .Then(new StandardMatcher())
            .Then(new EmberMatcher())
            .Then(new CleoMatcher())
            .Then(new NoProviderMatcher());
        // StandardMatcher should be after matchers with a provider, as it is the most generic.
        // Due to it matching patterns without season data.

        return first;
    }

    private static readonly string testName = "Bartender - Kami no Glass S01 1080p Dual Audio WEBRip AAC x265-EMBER";
    public static MatchInfo? Test(string fileName) => Chain.Match(fileName, testName);
}

/// <summary>
/// Represents the information extracted from a matched episode file name.
/// 
/// This class provides properties for the series name, season, episode, and provider.
/// It uses a dictionary to store the values, allowing for flexible addition of new fields.
/// </summary>
public class MatchInfo
{
    private readonly Dictionary<string, string> _values = [];

    public string Provider
    {
        get => Get("provider");
        set => Set("provider", value);
    }

    public string Series
    {
        get => Get("series");
        set => Set("series", value);
    }

    public string Season
    {
        get => Get("season");
        set => Set("season", value);
    }

    public string Episode
    {
        get => Get("episode");
        set => Set("episode", value);
    }

    public void Set(string key, string value)
        => _values[key] = value;

    public string Get(string key)
        => _values.TryGetValue(key, out var v) ? v : string.Empty;
}

