using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public static class LotStates
    {
        public static ILotState From(LotStatus status) => status switch
        {
            LotStatus.Draft => DraftLotState.Instance,
            LotStatus.Active => ActiveLotState.Instance,
            LotStatus.Finished => FinishedLotState.Instance,
            LotStatus.Paid => PaidLotState.Instance,
            LotStatus.Sended => SendedLotState.Instance,
            LotStatus.Delivered => DeliveredLotState.Instance,
            LotStatus.Closed => ClosedLotState.Instance,
            LotStatus.Deleted => DeletedLotState.Instance,
            LotStatus.Archived => ArchivedLotState.Instance,
            LotStatus.Cancelled => CancelledLotState.Instance,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Неизвестный статус лота.")
        };
    }
}
