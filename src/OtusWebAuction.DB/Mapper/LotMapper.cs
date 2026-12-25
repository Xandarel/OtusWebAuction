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
        [MapperIgnoreTarget(nameof(Lot.Images))]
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
        [MapperIgnoreTarget(nameof(Lot.Images))]
        public static partial void Apply(UpdateLotRequest request, Lot lot);

        [MapperIgnoreSource(nameof(Lot.LastUpdatedDate))]
        [MapperIgnoreSource(nameof(Lot.DeleteDate))]
        [MapperIgnoreSource(nameof(Lot.Bets))]
        [MapperIgnoreSource(nameof(Lot.Category))]
        [MapperIgnoreSource(nameof(Lot.User))]
        [MapperIgnoreSource(nameof(Lot.LotStateHistories))]
        [MapProperty(nameof(Lot.Images), nameof(LotDto.Images), Use = nameof(MapImages))]
        [MapProperty(nameof(Lot.Images), nameof(LotDto.CoverImageUrl), Use = nameof(MapCoverImageUrl))]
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
        [MapProperty(nameof(Lot.Images), nameof(LotShowcaseDto.CoverImageUrl), Use = nameof(MapCoverImageUrl))]
        public static partial LotShowcaseDto ToLotShowcaseDto(Lot lot);

        [UserMapping(Default = false)]
        // ФИО хранятся в Auth; в auction остаётся только Id.
        private static string MapSellerName(User user) => user.Id.ToString();

        [UserMapping(Default = false)]
        private static decimal? MapCurrentBet(List<Bet>? bets) =>
            bets?.MaxBy(static bet => bet.CreatedDate)?.AmountRate;

        [UserMapping(Default = false)]
        private static IReadOnlyList<LotImageDto> MapImages(List<LotImage>? images) =>
            images?
                .OrderBy(static image => image.SortOrder)
                .ThenBy(static image => image.Id)
                .Select(MapImage)
                .ToArray()
            ?? [];

        [UserMapping(Default = false)]
        private static string? MapCoverImageUrl(List<LotImage>? images)
        {
            LotImage? cover = images?.FirstOrDefault(static image => image.IsCover)
                ?? images?.OrderBy(static image => image.SortOrder).ThenBy(static image => image.Id).FirstOrDefault();

            return cover is null ? null : BuildImageUrl(cover.Id);
        }

        private static LotImageDto MapImage(LotImage image) => new()
        {
            Id = image.Id,
            Url = BuildImageUrl(image.Id),
            IsCover = image.IsCover,
            SortOrder = image.SortOrder
        };

        private static string BuildImageUrl(long imageId) => $"/Lot/GetImage/{imageId}";
    }
}
