using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public sealed class SendedLotState : LotStateBase
    {
        public static readonly SendedLotState Instance = new();

        private SendedLotState() : base(LotStatus.Sended)
        {
        }

        public override TransitionResult MarkDelivered() => TransitionResult.To(LotStatus.Delivered);
    }
}
