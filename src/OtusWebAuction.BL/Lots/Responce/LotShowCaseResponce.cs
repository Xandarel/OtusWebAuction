using OtusWebAuction.BL.Lots.Dto;

namespace OtusWebAuction.BL.Lots.Responce
{
    public sealed class LotShowCaseResponce
    {
        public required IEnumerable<LotShowcaseDto> Lots { get; init; }
        public required int TotalCount { get; init; }
    }
}
