using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public sealed class DeliveredLotState : LotStateBase
    {
        public static readonly DeliveredLotState Instance = new();

        private DeliveredLotState() : base(LotStatus.Delivered)
        {
        }

        public override TransitionResult Close() => TransitionResult.To(LotStatus.Closed);
    }
}
