using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public sealed class ArchivedLotState : LotStateBase
    {
        public static readonly ArchivedLotState Instance = new();

        private ArchivedLotState() : base(LotStatus.Archived)
        {
        }
    }
}
