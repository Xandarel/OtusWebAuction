using OtusWebAuction.BL.Lots.Dto;
using OtusWebAuction.BL.Lots.Request;
using OtusWebAuction.DB.Models;
using Riok.Mapperly.Abstractions;

namespace OtusWebAuction.DB.Mapper
{
    [Mapper(AllowNullPropertyAssignment = false)]
    public static partial class LotMapper
    {
        [MapperIgnoreTarget(nameof(Lot.Id))]
        [MapperIgnoreTarget(nameof(Lot.SellerId))]
        [MapperIgnoreTarget(nameof(Lot.Status))]
        [MapperIgnoreTarget(nameof(Lot.ModerationStatus))]
        [MapperIgnoreTarget(nameof(Lot.CreatedDate))]
        [MapperIgnoreTarget(nameof(Lot.LastUpdatedDate))]
        [MapperIgnoreTarget(nameof(Lot.DeleteDate))]
        [MapperIgnoreTarget(nameof(Lot.Category))]
        [MapperIgnoreTarget(nameof(Lot.User))]
        [MapperIgnoreTarget(nameof(Lot.Bets))]
        [MapperIgnoreTarget(nameof(Lot.LotStateHistories))]
        public static partial Lot ToLot(CreateLotRequest request);

        [MapperIgnoreTarget(nameof(Lot.Id))]
        [MapperIgnoreTarget(nameof(Lot.SellerId))]
        [MapperIgnoreTarget(nameof(Lot.Status))]
        [MapperIgnoreTarget(nameof(Lot.ModerationStatus))]
        [MapperIgnoreTarget(nameof(Lot.CreatedDate))]
        [MapperIgnoreTarget(nameof(Lot.LastUpdatedDate))]
        [MapperIgnoreTarget(nameof(Lot.DeleteDate))]
        [MapperIgnoreTarget(nameof(Lot.Category))]
        [MapperIgnoreTarget(nameof(Lot.User))]
        [MapperIgnoreTarget(nameof(Lot.Bets))]
        [MapperIgnoreTarget(nameof(Lot.LotStateHistories))]
        public static partial void Apply(UpdateLotRequest request, Lot lot);

        [MapperIgnoreSource(nameof(Lot.LastUpdatedDate))]
        [MapperIgnoreSource(nameof(Lot.DeleteDate))]
        [MapperIgnoreSource(nameof(Lot.Bets))]
        [MapperIgnoreSource(nameof(Lot.Category))]
        [MapperIgnoreSource(nameof(Lot.User))]
        [MapperIgnoreSource(nameof(Lot.LotStateHistories))]
        public static partial LotDto ToLotDto(Lot lot);

        [MapperIgnoreSource(nameof(Lot.CategoryId))]
        [MapperIgnoreSource(nameof(Lot.SellerId))]
        [MapperIgnoreSource(nameof(Lot.Category))]
        [MapperIgnoreSource(nameof(Lot.StartPrice))]
        [MapperIgnoreSource(nameof(Lot.BuyoutPrice))]
        [MapperIgnoreSource(nameof(Lot.MinStep))]
        [MapperIgnoreSource(nameof(Lot.Status))]
        [MapperIgnoreSource(nameof(Lot.ModerationStatus))]
        [MapperIgnoreSource(nameof(Lot.CreatedDate))]
        [MapperIgnoreSource(nameof(Lot.LastUpdatedDate))]
        [MapperIgnoreSource(nameof(Lot.DeleteDate))]
        [MapperIgnoreSource(nameof(Lot.EndAt))]
        [MapperIgnoreSource(nameof(Lot.LotStateHistories))]
        [MapProperty(nameof(Lot.User), nameof(LotShowcaseDto.SellerName), Use = nameof(MapSellerName))]
        [MapProperty(nameof(Lot.Bets), nameof(LotShowcaseDto.CurrentBet), Use = nameof(MapCurrentBet))]
        public static partial LotShowcaseDto ToLotShowcaseDto(Lot lot);

        [UserMapping(Default = false)]
        // ФИО хранятся в Auth; в auction остаётся только Id.
        private static string MapSellerName(User user) => user.Id.ToString();

        [UserMapping(Default = false)]
        private static decimal? MapCurrentBet(List<Bet>? bets) =>
            bets?.MaxBy(static bet => bet.CreatedDate)?.AmountRate;
    }
}
