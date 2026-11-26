namespace TorrentPipeline.Core.Log.Interfaces;
using ConsoleInstances.Utils;

public interface IConsoleInstance
{
    int CursorTop { get; }

    int BufferWidth { get; }

    ConsoleColor ForegroundColor { get; set; }

    public void ExecuteWithLock(Action action);
    
    public void WithColor(ConsoleColor color, Action action)
    {
        var originalColor = ForegroundColor;
        ForegroundColor = color;
        try
        {
            action();
        }
        finally
        {
            ForegroundColor = originalColor;
        }
    }
    
    void SetCursorPosition(int left, int top);

    void WriteLine(ConsoleLine value);
    void WriteLine();
}
