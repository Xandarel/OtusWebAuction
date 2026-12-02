using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public abstract class LotStateBase : ILotState
    {
        protected LotStateBase(LotStatus status) => Status = status;

        public LotStatus Status { get; }

        public virtual bool CanEdit => false;

        public virtual TransitionResult Publish() => TransitionResult.Deny(Status);
        public virtual TransitionResult Cancel() => TransitionResult.Deny(Status);
        public virtual TransitionResult Archive() => TransitionResult.Deny(Status);
        public virtual TransitionResult Delete() => TransitionResult.Deny(Status);
        public virtual TransitionResult Finish() => TransitionResult.Deny(Status);
        public virtual TransitionResult Pay() => TransitionResult.Deny(Status);
        public virtual TransitionResult MarkSent() => TransitionResult.Deny(Status);
        public virtual TransitionResult MarkDelivered() => TransitionResult.Deny(Status);
        public virtual TransitionResult Close() => TransitionResult.Deny(Status);
    }
}
