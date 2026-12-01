using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.BL.Bets.Dto
{
    public sealed class BetResultDto
    {
        public BetResultStatus Status { get; set; }

        public BetDto? Response { get; set; }

        public IReadOnlyList<BetDto>? Items { get; set; }

        public string? Message { get; set; }
    }
}
