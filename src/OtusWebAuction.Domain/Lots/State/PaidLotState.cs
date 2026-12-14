using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public sealed class PaidLotState : LotStateBase
    {
        public static readonly PaidLotState Instance = new();

        private PaidLotState() : base(LotStatus.Paid)
        {
        }

        public override TransitionResult MarkSent() => TransitionResult.To(LotStatus.Sended);
    }
}
