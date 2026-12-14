using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public sealed class FinishedLotState : LotStateBase
    {
        public static readonly FinishedLotState Instance = new();

        private FinishedLotState() : base(LotStatus.Finished)
        {
        }

        public override TransitionResult Pay() => TransitionResult.To(LotStatus.Paid);
    }
}
