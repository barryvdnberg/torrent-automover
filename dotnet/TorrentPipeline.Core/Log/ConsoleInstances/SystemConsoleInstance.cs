namespace TorrentPipeline.Core.Log.ConsoleInstances;
using Interfaces;
using Utils;

/// <summary>
/// Default <see cref="IConsoleInstance"/> implementation that forwards directly to <see cref="Console"/>.
/// </summary>
public sealed class SystemConsoleInstance : IConsoleInstance
{
    public static readonly SystemConsoleInstance Instance = new();

    public SystemConsoleInstance()
    {
    }

    public int CursorTop => Console.CursorTop;

    public int BufferWidth => Console.IsOutputRedirected ? 80 : Console.BufferWidth;

    public ConsoleColor ForegroundColor
    {
        get => Console.ForegroundColor;
        set => Console.ForegroundColor = value;
    }

    private static readonly object _lock = new();

    public void ExecuteWithLock(Action action)
    {
        lock (_lock)
        {
            action();
        }
    }
    public void SetCursorPosition(int left, int top) => Console.SetCursorPosition(left, top);

    public void WriteLine() => Console.WriteLine();

    public void WriteLine(ConsoleLine value) => Console.WriteLine(value);
}
