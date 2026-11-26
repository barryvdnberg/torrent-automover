namespace TorrentPipeline.Core.Log;
using ConsoleInstances.Utils;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Defines the log levels for the Logger class, allowing for categorization of log messages based on their severity and importance. The log levels are used to filter and control which messages are logged to the global and process-specific log files.
/// </summary>
public enum LogLevel
{
    Debug,
    Info,
    Warning,
    Error,
    Fatal
}

/// <summary>
/// A thread-safe logger that supports global and process-specific logging with configurable log levels.
/// The logger uses a singleton pattern to ensure that only one instance exists throughout the application.
/// </summary>
public abstract class Logger<T> where T : class
{
    protected static readonly Lazy<T> _instance = new(() =>
    {
        return (T)(Activator.CreateInstance(typeof(T), true) 
            ?? throw new InvalidOperationException($"Unable to create an instance of {typeof(T).FullName}"));
    });

    public static T Instance => _instance.Value;

    protected static readonly SemaphoreSlim _globalLoggerSemaphore = new(1, 1);
    
    // Global configurations can remain static so they share across all CRTP instances
    public abstract string LogBase {get; protected set; }
    public abstract string GlobalLogFileName { get; protected set; }
    public string GlobalLoggerPath => Path.Combine(LogBase, GlobalLogFileName);
    
    // Instance-level backing configurations
    public string SessionKey { get; }
    public LogLevel GlobalLoggerLevel { get; protected set; } = LogLevel.Info;
    public LogLevel ConsoleLoggerLevel { get; protected set; } = LogLevel.Debug;

    public Logger()
    {
        // generate a unique session key for this logger instance when the singleton is created
        SessionKey = Guid.NewGuid().ToString("N")[..8].ToUpper();
    }

    public static void SetGlobalLoggerLevel(LogLevel level)
    {
        if (Instance is Logger<T> baseInstance)
        {
            baseInstance.GlobalLoggerLevel = level;
        }
    }

    public static void SetConsoleLoggerLevel(LogLevel level)
    {
        if (Instance is Logger<T> baseInstance)
        {
            baseInstance.ConsoleLoggerLevel = level;
        }
    }

    /// <summary>
    /// Writes a log message to the specified log file in a thread-safe manner using a semaphore.
    /// This method ensures that only one thread can write to the log file at a time, preventing concurrent write issues and potential data corruption.
    /// </summary>
    /// <param name="message">The message to write to the log file.</param>
    /// <param name="semaphore">The semaphore used to synchronize access to the log file.</param>
    /// <param name="path">The path of the log file.</param>
    protected static void WriteLog(string message, SemaphoreSlim semaphore, string path)
    {
        semaphore.Wait();
        try
        {
            File.AppendAllText(
                path,
                message + Environment.NewLine
            );
        }
        finally
        {
            semaphore.Release();
        }
    }

    /// <summary>
    /// Logs a message with the specified content and log level.
    /// This method is thread-safe and ensures that log messages are written to the appropriate log files based on the configured log levels for global and process-specific logging.
    /// The log message will be formatted with a timestamp and session key for global logs, and with a timestamp for process-specific logs.
    /// If the log level of the message is below the configured log level for either logger, the message will not be logged to that logger.
    /// </summary>
    /// <param name="message">The message to log.</param>
    /// <param name="level">The log level of the message.</param>
    /// <param name="loggerLevelName">The name of the logger level (e.g., "DEBUG", "INFO", "WARN", "ERROR", "FATAL").</param>
    protected virtual void LogInternal(string message, LogLevel level, string loggerLevelName)
    {
        if (level >= GlobalLoggerLevel)
        {
            string formattedMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{SessionKey}] [{loggerLevelName}] {message}";
            
            WriteLog(formattedMessage, _globalLoggerSemaphore, GlobalLoggerPath);
        }
    }

    /// <summary>
    /// Logs a message to the console with the specified content and log level.
    /// </summary>
    /// <param name="line">The console line to log.</param>
    /// <param name="level">The log level of the message.</param>
    protected virtual void ConsoleLog(ConsoleLine line, LogLevel level)
    {
        if (level >= ConsoleLoggerLevel)
        {
            if (level == LogLevel.Debug)
            {
                ConsoleInstance.WithColor(ConsoleColor.DarkGray, () => ConsoleInstance.WriteLine(line));
            }
            else if ((int)level >= 2)
            {
                ConsoleInstance.WithColor(ConsoleColor.Yellow, () => ConsoleInstance.WriteLine(line));
            }
            else
            {
                ConsoleInstance.WriteLine(line);
            }
        }
    }

    /// <summary>
    /// Logs a message with the specified content and log level.
    /// </summary>
    /// <param name="message">The message to log.</param>
    /// <param name="level">The log level of the message.</param>
    /// <param name="loggerLevelName">The name of the logger level (e.g., "DEBUG", "INFO", "WARN", "ERROR", "FATAL").</param>
    protected static void Log(string message, LogLevel level, string loggerLevelName)
    {
        if (Instance is Logger<T> baseInstance)
        {
            baseInstance.ConsoleLog(new(message), level);
            baseInstance.LogInternal(message, level, loggerLevelName);
        }
    }

    protected static void LogPattern([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string pattern, object?[] args, LogLevel level, string loggerLevelName)
    {
        if (Instance is Logger<T> baseInstance)
        {
            baseInstance.ConsoleLog(new(pattern, args), level);
            baseInstance.LogInternal(string.Format(pattern, args), level, loggerLevelName);
        }
    }

    /// <summary>
    /// Logs a debug message with the specified content.
    /// Use this for detailed information that may be useful for diagnosing issues or understanding the application's behavior.
    /// </summary>
    /// <param name="message">The debug message to log.</param>
    public static void Debug(string message)
    {
        Log(message, LogLevel.Debug, "DEBUG");
    }

    /// <summary>
    /// Logs a debug message with the specified content and format pattern.
    /// Use this for detailed information that may be useful for diagnosing issues or understanding the application's behavior.
    /// </summary>
    /// <param name="pattern">The format pattern for the debug message.</param>
    /// <param name="args">The arguments to format the message.</param>
    public static void Debug([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string pattern, params object?[] args)
    {
        LogPattern(pattern, args, LogLevel.Debug, "DEBUG");
    }

    /// <summary>
    /// Logs an informational message with the specified content.
    /// Use this for relevant information that may be useful for understanding the application's behavior or state.
    /// </summary>
    /// <param name="message">The informational message to log.</param>
    public static void Info(string message)
    {
        Log(message, LogLevel.Info, "INFO");
    }

    /// <summary>
    /// Logs an informational message with the specified content and format pattern.
    /// Use this for relevant information that may be useful for understanding the application's behavior or state.
    /// </summary>
    /// <param name="pattern">The format pattern for the informational message.</param>
    /// <param name="args">The arguments to format the message.</param>
    public static void Info([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string pattern, params object?[] args)
    {
        LogPattern(pattern, args, LogLevel.Info, "INFO");
    }

    /// <summary>
    /// Logs a warning message with the specified content.
    /// Use this for recoverable issues that may require attention but do not terminate the application.
    /// A warning indicates that something unexpected occurred, but the application can continue running.
    /// </summary>
    /// <param name="message">The warning message to log.</param>
    public static void Warn(string message)
    {
        Log(message, LogLevel.Warning, "WARN");
    }

    /// <summary>
    /// Logs a warning message with the specified content and format pattern.
    /// Use this for recoverable issues that may require attention but do not terminate the application.
    /// A warning indicates that something unexpected occurred, but the application can continue running.
    /// </summary>
    /// <param name="pattern">The format pattern for the warning message.</param>
    /// <param name="args">The arguments to format the message.</param>
    public static void Warn([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string pattern, params object?[] args)
    {
        LogPattern(pattern, args, LogLevel.Warning, "WARN");
    }

    /// <summary>
    /// Logs an error message with the specified content.
    /// Use this for recoverable errors that may require attention but do not terminate the application.
    /// </summary>
    /// <param name="message">The error message to log.</param>
    public static void Error(string message)
    {
        Log(message, LogLevel.Error, "ERROR");
    }

    /// <summary>
    /// Logs an error message with the specified content and format pattern.
    /// Use this for recoverable errors that may require attention but do not terminate the application.
    /// </summary>
    /// <param name="pattern">The format pattern for the error message.</param>
    /// <param name="args">The arguments to format the message.</param>
    public static void Error([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string pattern, params object?[] args)
    {
        LogPattern(pattern, args, LogLevel.Error, "ERROR");
    }

    /// <summary>
    /// Logs a fatal error message and terminates the application.
    /// Use this for unrecoverable errors that require immediate attention.
    /// This method should be called when the application cannot continue running safely.
    /// </summary>
    /// <param name="message">The fatal error message to log.</param>
    public static void Fatal(string message)
    {
        Log(message, LogLevel.Fatal, "FATAL");
    }

    /// <summary>
    /// Logs a fatal error message with the specified content and format pattern, then terminates the application.
    /// Use this for unrecoverable errors that require immediate attention.
    /// This method should be called when the application cannot continue running safely.
    /// </summary>
    /// <param name="pattern">The format pattern for the fatal error message.</param>
    /// <param name="args">The arguments to format the message.</param>
    public static void Fatal([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string pattern, params object?[] args)
    {
        LogPattern(pattern, args, LogLevel.Fatal, "FATAL");
    }
}
