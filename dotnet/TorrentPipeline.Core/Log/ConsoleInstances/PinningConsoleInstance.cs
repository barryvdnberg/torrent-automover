namespace TorrentPipeline.Core.Log.ConsoleInstances;
using Interfaces;
using Utils;

using System.Threading.Channels;


public class PinningConsoleInstance : IConsoleInstance
{
    private readonly Channel<Action> _channel =
        Channel.CreateUnbounded<Action>(new UnboundedChannelOptions { SingleReader = true });

    private readonly Thread _thread;

    // private readonly ConsolePinningManager _pinningManager = new();

    private readonly List<PinnedLine> _lines = [];

    public IReadOnlyList<PinnedLine> Lines => _lines;

    public PinningConsoleInstance()
    {
        _thread = new Thread(Consume)
        {
            Name = "ConsoleOutput",
            IsBackground = true
        };
        _thread.Start();
    }

    private void Consume()
    {
        var reader = _channel.Reader;
        while (reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult())
        {
            while (reader.TryRead(out var action))
                action();
        }
    }

    // Runs the action directly when already on the dedicated thread; otherwise queues it
    // as fire-and-forget so the caller is never blocked for simple writes.
    private void Dispatch(Action action)
    {
        if (Thread.CurrentThread == _thread)
            action();
        else
            _channel.Writer.TryWrite(action);
    }

    /// <summary>
    /// Posts <paramref name="action"/> to the dedicated console thread and blocks the
    /// caller until it completes. Re-entrant calls from the dedicated thread itself
    /// execute synchronously to avoid deadlock.
    /// </summary>
    public void ExecuteWithLock(Action action)
    {
        if (Thread.CurrentThread == _thread)
        {
            action();
            return;
        }

        using var done = new ManualResetEventSlim(false);
        _channel.Writer.TryWrite(() => { action(); done.Set(); });
        done.Wait();
    }
    
    public void WithColor(ConsoleColor color, Action action)
    {
        ExecuteWithLock(() =>
        {
            var originalColor = Console.ForegroundColor;
            Console.ForegroundColor = color;
            try
            {
                action();
            }
            finally
            {
                Console.ForegroundColor = originalColor;
            }
        });
    }

    // These are only valid when accessed on the dedicated thread (i.e. inside ExecuteWithLock),
    // because only then is it guaranteed that all preceding writes have already executed.
    public int CursorTop => Console.CursorTop;
    public int BufferWidth => Console.BufferWidth;

    public ConsoleColor ForegroundColor
    {
        get => Console.ForegroundColor;
        set => Dispatch(() => Console.ForegroundColor = value);
    }

    public void SetCursorPosition(int left, int top) => Dispatch(() => Console.SetCursorPosition(left, top));
    
    // public void WriteLine(string? value)
    // {
    //     value ??= string.Empty;
    //     // int lines = Lines.Count;
    //     // int cursorStart = CursorTop;
    //     ExecuteWithLock(() =>
    //     {
    //         int cursorRow = CursorTop;
    //         // SetCursorPosition(0, cursorStart - lines);
    //         SetCursorPosition(0, cursorRow - _lines.Count);

    //         Console.WriteLine(value.PadRight(BufferWidth));

    //         RenderPinnedLines(cursorRow + 1);
    //     });
    // }

    public void WriteLine(ConsoleLine value)
    {
        ExecuteWithLock(() =>
        {
            int cursorRow = CursorTop;
            SetCursorPosition(0, cursorRow - _lines.Count);

            Console.WriteLine(value.ToString().PadRight(BufferWidth));

            RenderPinnedLines(cursorRow + 1);
        });
    }

    public void WriteLine() => WriteLine("");

    public void WritePinned(ConsoleLine value)
    {
        Console.WriteLine(value.ToString().PadRight(BufferWidth));
    }

    /// <summary>
    /// Insert a pinned line at a specific index in the console output. 
    /// The index determines the vertical position of the line relative to other pinned lines. 
    /// Lines with lower index values will appear below lines with higher index values. 
    /// If a line is inserted at an index that is already occupied, all lines at that index and above will be shifted up to make room for the new line.
    /// </summary>
    /// <param name="index">The vertical order of the pinned line.</param>
    /// <param name="renderer">The action that renders the content of the reserved line.</param>
    /// <returns>The reserved ConsoleLineReserver instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the index is less than 0 or greater than the number of existing lines.</exception>
    public PinnedLine ReserveAt(int index, Action<PinningConsoleInstance> renderer)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(index));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _lines.Count, nameof(index));

        var reserver = new PinnedLine(renderer, this);


        ExecuteWithLock(() =>
        {
            Console.WriteLine();
            _lines.Insert(index, reserver);
            RenderPinnedLines(CursorTop);
        });

        return reserver;
    }

    /// <summary>
    /// Insert a pinned line at the lowest position in the pinned area.
    /// </summary>
    /// <param name="renderer">The action that renders the content of the reserved line.</param>
    /// <returns>The reserved PinnedLine instance.</returns>
    public PinnedLine ReserveBottom(Action<PinningConsoleInstance> renderer)
    {
        return ReserveAt(0, renderer);
    }

    /// <summary>
    /// Insert a pinned line at the highest position in the pinned area.
    /// </summary>
    /// <param name="renderer">The action that renders the content of the reserved line.</param>
    /// <returns>The reserved PinnedLine instance.</returns>
    public PinnedLine ReserveTop(Action<PinningConsoleInstance> renderer)
    {
        return ReserveAt(_lines.Count, renderer);
    }


    public void Release(PinnedLine reserver)
    {
        if (!_lines.Remove(reserver))
        {
            return;
        }

        ExecuteWithLock(() =>
        {
            int cursorRow = CursorTop;

            SetCursorPosition(0, cursorRow - 1);
            
            // first set the line to emtpy
            Console.Write("".PadRight(BufferWidth));

            RenderPinnedLines(cursorRow - 1);
        });
    }

    public void Render()
    {
        ExecuteWithLock(() =>
        {
            RenderPinnedLines(CursorTop);
        });
    }

    private void RenderPinnedLines(int cursorRow)
    {
        SetCursorPosition(0, cursorRow);
        for (int i = _lines.Count - 1; i >= 0; i--)
        {
            _lines[i].Render(i);
        }
        SetCursorPosition(0, cursorRow);
    }
}