using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public sealed class ActiveLotState : LotStateBase
    {
        public static readonly ActiveLotState Instance = new();

        private ActiveLotState() : base(LotStatus.Active)
        {
        }

        public override TransitionResult Finish() => TransitionResult.To(LotStatus.Finished);

        public override TransitionResult Cancel() => TransitionResult.To(LotStatus.Cancelled);
    }
}
