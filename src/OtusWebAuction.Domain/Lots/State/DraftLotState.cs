using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public sealed class DraftLotState : LotStateBase
    {
        public static readonly DraftLotState Instance = new();

        private DraftLotState() : base(LotStatus.Draft)
        {
        }

        public override bool CanEdit => true;

        public override TransitionResult Publish() => TransitionResult.To(LotStatus.Active);

        public override TransitionResult Cancel() => TransitionResult.To(LotStatus.Cancelled);

        public override TransitionResult Archive() => TransitionResult.To(LotStatus.Archived);

        public override TransitionResult Delete() => TransitionResult.To(LotStatus.Deleted);
    }
}
