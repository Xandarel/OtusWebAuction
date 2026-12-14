using OtusWebAuction.BL.Bets.Dto;
using OtusWebAuction.DB.Models;
using Riok.Mapperly.Abstractions;

namespace OtusWebAuction.DB.Mapper
{
    [Mapper(AllowNullPropertyAssignment = false)]
    public static partial class BetMapper
    {
        [MapperIgnoreSource(nameof(Bet.Lot))]
        [MapperIgnoreSource(nameof(Bet.Customer))]
        public static partial BetDto ToBetDto(Bet bet);
    }
}
