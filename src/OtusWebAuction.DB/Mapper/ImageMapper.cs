using OtusWebAuction.BL.Lots.Dto;
using OtusWebAuction.DB.Models;
using Riok.Mapperly.Abstractions;

namespace OtusWebAuction.DB.Mapper
{
    [Mapper(AllowNullPropertyAssignment = false)]
    public static partial class ImageMapper
    {
        [MapperIgnoreTarget(nameof(LotImage.Id))]
        [MapperIgnoreTarget(nameof(LotImage.Lot))]
        [MapperIgnoreSource(nameof(NewLotImage.IsCover))]
        [MapValue(nameof(LotImage.IsCover), false)]
        public static partial LotImage ToLotImage(NewLotImage image, long lotId, int sortOrder, DateTime createdDate);
    }
}
