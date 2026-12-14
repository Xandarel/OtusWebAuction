using OtusWebAuction.BL.Bets.Dto;
using OtusWebAuction.BL.Bets.Request;

namespace OtusWebAuction.BL.Interfaces.Bet
{
    public interface IBetRepository
    {
        Task<BetDto?> GetByIdAsync(long id, CancellationToken ct);
        Task<IReadOnlyList<BetDto>> GetByLotIdAsync(long lotId, CancellationToken ct);
        Task<decimal?> GetMaxAmountByLotIdAsync(long lotId, CancellationToken ct);
        Task<BetDto> CreateBetAsync(CreateBetRequest request, Guid customerId, CancellationToken ct);
    }
}
