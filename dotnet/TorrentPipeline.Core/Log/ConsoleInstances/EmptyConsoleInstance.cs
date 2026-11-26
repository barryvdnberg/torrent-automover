namespace TorrentPipeline.Core.Log.ConsoleInstances;
using Interfaces;
using Utils;

/// <summary>
/// An <see cref="IConsoleInstance"/> implementation that does not write to the console at all.
/// </summary>
public sealed class EmptyConsoleInstance : IConsoleInstance
{
    public static readonly EmptyConsoleInstance Instance = new();

    public EmptyConsoleInstance()
    {
    }

    public int CursorTop => Console.CursorTop;

    public int BufferWidth => 80;

    public ConsoleColor ForegroundColor
    {
        get => Console.ForegroundColor;
        set => Console.ForegroundColor = value;
    }

    public void ExecuteWithLock(Action action)
    {
    }
    public void SetCursorPosition(int left, int top)
    {
    }

    public void WriteLine()
    {
    }

    public void WriteLine(ConsoleLine value)
    {
    }
}
