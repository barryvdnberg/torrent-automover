namespace TorrentPipeline.Cli.Commands;

using Microsoft.Extensions.Configuration;

public abstract class CliCommand
{
    /// <summary>
    /// Executes the command with the provided arguments.
    /// </summary>
    /// <param name="args">The command-line arguments to pass to the command.</param>
    protected abstract void Run(string[] args);
    /// <summary>
    /// Validates the command-line arguments for the specific command.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown when the arguments are invalid.</exception>
    /// <param name="args">The command-line arguments to validate.</param>
    protected abstract void ValidateArguments(string[] args);
    /// <summary>
    /// Creates and initializes the configuration for the command.
    /// </summary>
    protected abstract void CreateConfig();
    /// <summary>
    /// Gets the configuration root for the application, which includes settings from appsettings.json and environment variables.
    /// </summary>
    /// <returns>The configuration root for the application.</returns>
    protected static IConfigurationRoot Configuration => new ConfigurationBuilder()
        .AddJsonFile("appsettings.json", optional: true)
        .AddEnvironmentVariables("PIPELINE_")
        .Build();
}