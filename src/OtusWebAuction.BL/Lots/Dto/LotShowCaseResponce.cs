namespace OtusWebAuction.BL.Lots.Dto
{
    public sealed class LotShowCaseResponce
    {
        public required IEnumerable<LotShowcaseDto> Lots { get; init; }
        public required int TotalCount { get; init; }
    }
}
