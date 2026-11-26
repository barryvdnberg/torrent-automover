namespace TorrentPipeline.Core.Transfer.Printers.Interfaces;
using Log.ConsoleInstances.Utils;

public interface IPrintingManager : IDisposable
{
    public void WriteLine(ConsoleLine message);
}