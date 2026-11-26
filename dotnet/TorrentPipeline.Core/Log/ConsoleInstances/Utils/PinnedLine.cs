namespace TorrentPipeline.Core.Log.ConsoleInstances.Utils;

public class PinnedLine(Action<PinningConsoleInstance> action, PinningConsoleInstance consoleOutput)
{
    private readonly Action<PinningConsoleInstance> _action = action;
    private readonly PinningConsoleInstance _consoleOutput = consoleOutput;

    public void Render(int index)
    {
        int cursorRow = _consoleOutput.CursorTop;
        _consoleOutput.SetCursorPosition(0, Math.Max(0, cursorRow - 1 - index));
        _action(_consoleOutput);
        _consoleOutput.SetCursorPosition(0, cursorRow);
    }
}