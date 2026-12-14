using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.Domain.Lots.State
{
    public sealed class DeletedLotState : LotStateBase
    {
        public static readonly DeletedLotState Instance = new();

        private DeletedLotState() : base(LotStatus.Deleted)
        {
        }
    }
}
