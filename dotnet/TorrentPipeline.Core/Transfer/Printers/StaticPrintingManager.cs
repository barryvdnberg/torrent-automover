namespace TorrentPipeline.Core.Transfer.Printers;
using Interfaces;
using Log;
using Log.ConsoleInstances;
using Log.ConsoleInstances.Utils;

internal class StaticPrintingManager : IPrintingManager
{
    internal StaticPrintingManager(Sftp.SftpMover sftpMover, TransferInfo transferInfo)
    {
        ConsoleInstance.Instance = new SystemConsoleInstance();
    }

    public void WriteLine(ConsoleLine message)
    {
        ConsoleInstance.WriteLine(message);
    }

    public void Dispose()
    {
        ConsoleInstance.Instance = new SystemConsoleInstance();
    }

}