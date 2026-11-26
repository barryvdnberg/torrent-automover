namespace TorrentPipeline.Core.Transfer.Printers.Utils;

/// <summary>
/// Pure calculation helpers for progress-bar text and update throttling, extracted
/// from <see cref="ConsoleProgressPrinter"/> so they can be reasoned about (and tested)
/// independently of console rendering.
/// </summary>
public static class ProgressBarFormatter
{
    /// <summary>
    /// Determines whether a file-progress update should be rendered, throttling to once
    /// per 10% bucket. Always renders at completion (percent >= 100).
    /// </summary>
    /// <param name="percent">The current file progress percentage.</param>
    /// <param name="lastBucket">The last bucket that was rendered (-1 if none yet).</param>
    /// <param name="bucket">The bucket corresponding to <paramref name="percent"/>.</param>
    public static bool ShouldRenderFileProgress(int percent, int lastBucket, out int bucket)
    {
        bucket = percent;
        return percent >= 100 || bucket > lastBucket;
    }

    /// <summary>
    /// Builds a 10-segment progress bar (e.g. "==>-------") for a file transfer percentage.
    /// </summary>
    public static string BuildFileProgressBar(int percent)
    {
        int filledSegments = percent / 10;
        return new string('=', Math.Max(0, filledSegments - 1))
            + new string('>', filledSegments > 0 ? 1 : 0)
            + new string('-', Math.Max(0, 10 - filledSegments));
    }

    /// <summary>
    /// Builds a filled/empty progress bar of the given width for the overall transfer.
    /// </summary>
    public static string BuildOverallProgressBar(int uploaded, int total, int barWidth)
    {
        if (total <= 0)
        {
            return new string('-', barWidth);
        }

        int filled = Math.Min(barWidth, (int)Math.Round((double)uploaded / total * barWidth));

        return new string('#', filled) + new string('-', barWidth - filled);
    }

    /// <summary>
    /// Calculates a rounded percentage of <paramref name="part"/> out of <paramref name="total"/>, or 0 if total is not positive.
    /// </summary>
    public static int CalculatePercent(int part, int total)
    {
        return total > 0 ? (int)Math.Round((double)part / total * 100) : 0;
    }
}
