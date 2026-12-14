using Microsoft.EntityFrameworkCore;
using OtusWebAuction.BL.Bets.Dto;
using OtusWebAuction.BL.Bets.Request;
using OtusWebAuction.BL.Interfaces.Bet;
using OtusWebAuction.DB.Context;
using OtusWebAuction.DB.Mapper;
using OtusWebAuction.DB.Models;

namespace OtusWebAuction.DB.Repositories
{
    public sealed class BetRepository(AuctionDbContext dbContext) : IBetRepository
    {
        public async Task<BetDto?> GetByIdAsync(long id, CancellationToken ct)
        {
            Bet? bet = await dbContext.Bets
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id, ct);
            if (bet is null)
            {
                return null;
            }

            return BetMapper.ToBetDto(bet);
        }

        public async Task<IReadOnlyList<BetDto>> GetByLotIdAsync(long lotId, CancellationToken ct)
        {
            List<Bet> bets = await dbContext.Bets
                .AsNoTracking()
                .Where(x => x.LotId == lotId)
                .OrderByDescending(x => x.AmountRate)
                .ThenByDescending(x => x.CreatedDate)
                .ToListAsync(ct);

            return bets.Select(BetMapper.ToBetDto).ToList();
        }

        public async Task<decimal?> GetMaxAmountByLotIdAsync(long lotId, CancellationToken ct)
        {
            if (!await dbContext.Bets.AnyAsync(x => x.LotId == lotId, ct))
            {
                return null;
            }

            return await dbContext.Bets
                .Where(x => x.LotId == lotId)
                .MaxAsync(x => x.AmountRate, ct);
        }

        public async Task<BetDto> CreateBetAsync(CreateBetRequest request, Guid customerId, CancellationToken ct)
        {
            Bet bet = new()
            {
                Id = 0,
                LotId = request.LotId,
                CustomerId = customerId,
                AmountRate = request.AmountRate,
                CreatedDate = DateTime.UtcNow,
                Lot = null!,
                Customer = null!
            };

            await dbContext.Bets.AddAsync(bet, ct);
            await dbContext.SaveChangesAsync(ct);

            return BetMapper.ToBetDto(bet);
        }
    }
}
