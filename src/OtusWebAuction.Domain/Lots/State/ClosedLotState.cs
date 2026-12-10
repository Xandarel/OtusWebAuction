using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public sealed class ClosedLotState : LotStateBase
    {
        public static readonly ClosedLotState Instance = new();

        private ClosedLotState() : base(LotStatus.Closed)
        {
        }
    }
}
