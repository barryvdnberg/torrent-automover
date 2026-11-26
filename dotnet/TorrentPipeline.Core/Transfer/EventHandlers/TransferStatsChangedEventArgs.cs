namespace TorrentPipeline.Core.Transfer.EventHandlers;

public class TransferInfoChangedEventArgs(TransferInfo transferInfo) : EventArgs
{
    public TransferInfo TransferInfo {get;} = transferInfo;
}