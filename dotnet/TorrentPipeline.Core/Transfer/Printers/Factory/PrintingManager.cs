namespace TorrentPipeline.Core.Transfer.Printers.Factory;
using Interfaces;
using Log;
using Log.ConsoleInstances;

public enum PrintingManagerType
{
    Null,
    Static,
    Adaptive,
    Any
}
public static class PrintingManager
{
    private static PrintingManagerType _standardPrinter = PrintingManagerType.Any;

    public static PrintingManagerType StandardPrinter
    {
        // get is not needed, add only if we have it for debugging purposes (not yet)
        set => _standardPrinter = value;
    }

    internal static IPrintingManager Create(Sftp.SftpMover sftpMover, TransferInfo transferInfo)
    {
        if (_standardPrinter == PrintingManagerType.Null)
        {
            return new NullPrintingManager(sftpMover, transferInfo);
        }

        if (_standardPrinter == PrintingManagerType.Static)
        {
            return new StaticPrintingManager(sftpMover, transferInfo);
        }

        if (_standardPrinter == PrintingManagerType.Adaptive)
        {
            return new AdaptivePrintingManager(sftpMover, transferInfo);
        }

        // PrintingManagerType.Any: Determine the best printing manager based on the console instance and capabilities

        if (ConsoleInstance.Instance is EmptyConsoleInstance)
        {
            return new NullPrintingManager(sftpMover, transferInfo);
        }
        
        try
        {
            var _ = Console.CursorTop;
            return new AdaptivePrintingManager(sftpMover, transferInfo);
        }
        catch
        {
            return new StaticPrintingManager(sftpMover, transferInfo);
        }
    }
}