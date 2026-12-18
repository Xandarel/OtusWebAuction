using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using OtusWebAuction.BL.Bets.Dto;
using OtusWebAuction.BL.Interfaces.Bet;
using OtusWebAuction.DB.Context;
using OtusWebAuction.DB.Mapper;
using OtusWebAuction.DB.Models;
using OtusWebAuction.Domain.Bets;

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

        public async Task<ILotBetLock?> LockLotAsync(long lotId, CancellationToken ct)
        {
            IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(ct);
            try
            {
                bool found = await LockLotRowAsync(lotId, transaction, ct);
                if (!found)
                {
                    await transaction.RollbackAsync(ct);
                    await transaction.DisposeAsync();
                    return null;
                }

                return new LotBetLock(transaction);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                await transaction.DisposeAsync();
                throw;
            }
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

        private async Task<bool> LockLotRowAsync(long lotId, IDbContextTransaction transaction, CancellationToken ct)
        {
            DbConnection connection = dbContext.Database.GetDbConnection();
            if (connection.State != ConnectionState.Open)
            {
                await connection.OpenAsync(ct);
            }

            await using DbCommand command = connection.CreateCommand();
            command.Transaction = transaction.GetDbTransaction();
            command.CommandText = """SELECT "Id" FROM "Lots" WHERE "Id" = @id AND "DeleteDate" IS NULL FOR UPDATE""";

            DbParameter id = command.CreateParameter();
            id.ParameterName = "id";
            id.Value = lotId;
            command.Parameters.Add(id);

            await using DbDataReader reader = await command.ExecuteReaderAsync(ct);
            return await reader.ReadAsync(ct);
        }

        private sealed class LotBetLock(IDbContextTransaction transaction) : ILotBetLock
        {
            private bool _committed;

            public async Task CommitAsync(CancellationToken ct)
            {
                await transaction.CommitAsync(ct);
                _committed = true;
            }

            public async ValueTask DisposeAsync()
            {
                if (!_committed)
                {
                    await transaction.RollbackAsync();
                }

                await transaction.DisposeAsync();
            }
        }
    }
}
