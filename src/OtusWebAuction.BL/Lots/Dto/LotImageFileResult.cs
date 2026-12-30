using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.BL.Lots.Dto
{
    public sealed class LotImageFileResult
    {
        public LotResultStatus Status { get; init; }

        public string? Message { get; init; }

        public byte[]? Content { get; init; }

        public string? ContentType { get; init; }
    }
}
