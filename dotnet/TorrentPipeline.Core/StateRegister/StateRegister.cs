namespace TorrentPipeline.Core.StateRegister;
using Log;
using System.Text.Json;
using System.Text.RegularExpressions;
public enum StateRegisterType
{
    Failed,
    Completed,
    Transferred,
}
public class StateRegister
{
    private static readonly string _jsonFilePath = Path.Combine(LogConfig.Current.LogPath, "state.json");
    private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    /// <summary>
    /// Saves the state of a file based on its series name, season, and episode number.
    /// </summary>
    /// <param name="seriesName">The name of the series.</param>
    /// <param name="season">The season number.</param>
    /// <param name="episode">The episode number.</param>
    /// <param name="type">The state type to save for the file.</param>
    public static void SaveFileState(string seriesName, int season, int episode, StateRegisterType type)
    {
        seriesName = seriesName.Trim();

        var state = LoadState();
        if (!state.TryGetValue(seriesName, out SortedDictionary<int, SortedDictionary<int, string>>? seriesValue))
        {
            seriesValue = [];
            state[seriesName] = seriesValue;
        }

        if (!seriesValue.TryGetValue(season, out SortedDictionary<int, string>? seasonValue))
        {
            seasonValue = [];
            seriesValue[season] = seasonValue;
        }

        seasonValue[episode] = type.ToString();

        File.WriteAllText(_jsonFilePath, JsonSerializer.Serialize(state, _jsonOptions));
    }

    /// <summary>
    /// Saves the state of a file based on its name by extracting the series name and episode identifier from the file name.
    /// The file name is expected to be in the format "Example Series Name S01E01.ext"
    /// </summary>
    /// <param name="fileName">The name of the file to extract the series name and episode identifier from.</param>
    /// <param name="type">The state type to save for the file.</param>
    public static void SaveFileState(string fileName, StateRegisterType type)
    {
        string seriesName = Path.GetFileNameWithoutExtension(fileName);
        
        // please change this regex to start with a [...] tag at the start don't capture this (just before (?<series>.+?)\s+S(?<season>\d+)E(?<episode>\d+)
        string pattern = @"^\[.*?\]\s+(?<series>.+?)\s+S(?<season>\d+)E(?<episode>\d+)";

        var match = Regex.Match(seriesName, pattern);

        if (match.Success)
        {
            seriesName = match.Groups["series"].Value;
            int season = int.Parse(match.Groups["season"].Value);
            int episode = int.Parse(match.Groups["episode"].Value);
            SaveFileState(seriesName, season, episode, type);
        }
        else
        {
            throw new Exception("Could not extract series name and identifier from file name: " + fileName);
        }
    }

    public static SortedDictionary<string, SortedDictionary<int, SortedDictionary<int, string>>> LoadState()
    {
        if (!File.Exists(_jsonFilePath))
        {
            return [];
        }

        string json = File.ReadAllText(_jsonFilePath);

        var raw = JsonSerializer.Deserialize<Dictionary<string, Dictionary<int, Dictionary<int, string>>>>(json) ?? [];
        
        var sorted = new SortedDictionary<string, SortedDictionary<int, SortedDictionary<int, string>>>();

        foreach (var (series, seasons) in raw)
        {
            var sortedSeasons = new SortedDictionary<int, SortedDictionary<int, string>>();

            foreach ((int season, Dictionary<int, string> episodes) in seasons)
            {
                sortedSeasons[season] = new SortedDictionary<int, string>(episodes);
            }
            
            sorted[series] = sortedSeasons;
        }
        return sorted;
    }

}