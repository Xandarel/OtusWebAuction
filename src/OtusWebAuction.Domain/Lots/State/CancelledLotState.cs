using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public sealed class CancelledLotState : LotStateBase
    {
        public static readonly CancelledLotState Instance = new();

        private CancelledLotState() : base(LotStatus.Cancelled)
        {
        }
    }
}
