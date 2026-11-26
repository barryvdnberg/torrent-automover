namespace TorrentPipeline.Core.Transfer.Printers;
using Interfaces;
using Log;
using Log.ConsoleInstances;
using Log.ConsoleInstances.Utils;

internal class NullPrintingManager : IPrintingManager
{
    internal NullPrintingManager(Sftp.SftpMover sftpMover, TransferInfo transferInfo)
    {
    }

    public void WriteLine(ConsoleLine message)
    {
    }

    public void Dispose()
    {
    }

}