using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public interface ILotState
    {
        LotStatus Status { get; }

        bool CanEdit { get; }

        TransitionResult Publish();
        TransitionResult Cancel();
        TransitionResult Archive();
        TransitionResult Delete();
        TransitionResult Finish();
        TransitionResult Pay();
        TransitionResult MarkSent();
        TransitionResult MarkDelivered();
        TransitionResult Close();
    }

    public readonly record struct TransitionResult(bool Allowed, LotStatus Status)
    {
        public static TransitionResult Deny(LotStatus current) => new(false, current);
        public static TransitionResult To(LotStatus next) => new(true, next);
    }
}
