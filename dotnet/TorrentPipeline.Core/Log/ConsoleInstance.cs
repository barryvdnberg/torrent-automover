namespace TorrentPipeline.Core.Log;
using Interfaces;
using ConsoleInstances;
using ConsoleInstances.Utils;

public class ConsoleInstance
{
    private static IConsoleInstance _consoleOutput = SystemConsoleInstance.Instance;

    public static IConsoleInstance Instance
    {
        get => _consoleOutput;
        set => _consoleOutput = value ?? throw new ArgumentNullException(nameof(value));
    }

    public static int CursorTop => _consoleOutput.CursorTop;

    public static int BufferWidth => _consoleOutput.BufferWidth;

    public static ConsoleColor ForegroundColor
    {
        get
        {
            return _consoleOutput.ForegroundColor;
        }
        set
        {
            _consoleOutput.ForegroundColor = value; 
        }
    }

    public static IConsoleInstance GetConsoleOutput()
    {
        return _consoleOutput;
    }

    public static void ExecuteWithLock(Action action)
    {
        _consoleOutput.ExecuteWithLock(action);
    }

    public static void WithColor(ConsoleColor color, Action action)
    {
        _consoleOutput.WithColor(color, action);
    }

    public static void SetCursorPosition(int left, int top)
    {
        _consoleOutput.SetCursorPosition(left, top);
    }

    public static void WriteLine(ConsoleLine value)
    {
        _consoleOutput.WriteLine(value);
    }

    public static void WriteLine()
    {
        _consoleOutput.WriteLine();
    }
}