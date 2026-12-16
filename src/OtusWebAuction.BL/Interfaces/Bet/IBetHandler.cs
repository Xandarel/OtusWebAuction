using OtusWebAuction.BL.Bets.Dto;
using OtusWebAuction.Domain.Bets;

namespace OtusWebAuction.BL.Interfaces.Bet
{
    public interface IBetHandler
    {
        Task<BetResultDto> CreateBet(CreateBetRequest request, Guid customerId, CancellationToken ct);
        Task<BetResultDto> GetBet(long id, CancellationToken ct);
        Task<BetResultDto> GetBetsByLot(long lotId, CancellationToken ct);
    }
}
