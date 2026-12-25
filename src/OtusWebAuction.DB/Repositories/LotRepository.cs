using Microsoft.EntityFrameworkCore;
using OtusWebAuction.BL.Interfaces.Lot;
using OtusWebAuction.BL.Lots.Dto;
using OtusWebAuction.BL.Lots.Request;
using OtusWebAuction.BL.Lots.Responce;
using OtusWebAuction.DB.Context;
using OtusWebAuction.DB.Mapper;
using OtusWebAuction.DB.Models;
using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.DB.Repositories
{
    public sealed class LotRepository(AuctionDbContext dbContext) : ILotRepository
    {
        public async Task<LotDto?> GetByIdAsync(long id, CancellationToken ct)
        {
            var lot = await dbContext.Lots
                .AsNoTracking()
                .Include(x => x.Images)
                .FirstOrDefaultAsync(x => x.Id == id, ct);
            if (lot is null)
            {
                return null;
            }

            return LotMapper.ToLotDto(lot);
        }

        // Удалённые лоты отсекаются глобальным query filter из LotConfiguration.
        public Task<bool> ExistsAsync(long id, CancellationToken ct) =>
            dbContext.Lots.AnyAsync(x => x.Id == id, ct);

        public async Task<LotDto> CreateLotAsync(CreateLotRequest request, Guid sellerId, LotStatus initialStatus, CancellationToken ct)
        {
            DateTime now = DateTime.UtcNow;
            Lot lot = LotMapper.ToLot(request);
            lot.SellerId = sellerId;
            lot.Status = initialStatus;
            lot.ModerationStatus = ModerationStatus.Approved;
            lot.CreatedDate = now;
            lot.LastUpdatedDate = now;
            await dbContext.Lots.AddAsync(lot, ct);
            await dbContext.SaveChangesAsync(ct);

            return LotMapper.ToLotDto(lot);
        }

        public async Task<LotDto?> UpdateLotAsync(long id, UpdateLotRequest request, CancellationToken ct)
        {
            Lot? lot = await dbContext.Lots
                .Include(x => x.Images)
                .FirstOrDefaultAsync(x => x.Id == id, ct);
            if (lot is null)
            {
                return null;
            }

            LotMapper.Apply(request, lot);
            lot.LastUpdatedDate = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(ct);

            return LotMapper.ToLotDto(lot);
        }

        public async Task<bool> DeleteLotAsync(long id, CancellationToken ct)
        {
            Lot? lot = await dbContext.Lots
                .FirstOrDefaultAsync(x => x.Id == id, ct);
            if (lot is null)
            {
                return false;
            }

            lot.DeleteDate = DateTime.UtcNow;
            lot.LastUpdatedDate = DateTime.UtcNow;
            lot.Status = LotStatus.Deleted;
            await dbContext.SaveChangesAsync(ct);

            return true;
        }

        public async Task<LotDto?> SendToModerateAsync(long id, CancellationToken ct)
        {
            Lot? lot = await dbContext.Lots
                .Include(x => x.Images)
                .FirstOrDefaultAsync(x => x.Id == id, ct);
            if (lot is null)
            {
                return null;
            }

            lot.ModerationStatus = ModerationStatus.Moderating;
            lot.LastUpdatedDate = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(ct);

            return LotMapper.ToLotDto(lot);
        }

        public async Task<LotDto?> ApproveModerate(long id, CancellationToken ct)
        {
            Lot? lot = await dbContext.Lots
                .Include(x => x.Images)
                .FirstOrDefaultAsync(x => x.Id == id, ct);
            if (lot is null)
            {
                return null;
            }

            lot.ModerationStatus = ModerationStatus.Approved;
            lot.LastUpdatedDate = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(ct);

            return LotMapper.ToLotDto(lot);
        }

        public async Task<LotDto?> RejectLotAsync(long id, CancellationToken ct)
        {
            Lot? lot = await dbContext.Lots
                .Include(x => x.Images)
                .FirstOrDefaultAsync(x => x.Id == id, ct);
            if (lot is null)
            {
                return null;
            }

            lot.ModerationStatus = ModerationStatus.Rejected;
            lot.LastUpdatedDate = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(ct);

            return LotMapper.ToLotDto(lot);
        }

        public async Task<bool> CategoryExistsAsync(int categoryId, CancellationToken ct) =>
            await dbContext.Categories.AnyAsync(x => x.Id == categoryId && x.IsActive == true, ct);

        public Task<bool> HasBetsAsync(long lotId, CancellationToken ct) =>
            dbContext.Bets.AnyAsync(b => b.LotId == lotId, ct);
        public Task<LotStatus?> GetLotStatusById(long lotId, CancellationToken ct)
        {
            return dbContext.Lots
                .AsNoTracking()
                .Where(x => x.Id == lotId)
                .Select(x => (LotStatus?)x.Status)
                .FirstOrDefaultAsync(ct);
        }

        public async Task ChangeLotStatus(long lotId, LotStatus newStatus, CancellationToken ct)
        {
            await dbContext.Lots
                .Where(x => x.Id == lotId)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(lot => lot.Status, newStatus)
                    .SetProperty(lot => lot.LastUpdatedDate, DateTime.UtcNow), ct);
        }

        public Task<int> ChangeLotStatusFrom(long lotId, LotStatus requiredStatus, LotStatus newStatus, CancellationToken ct)
        {
            return dbContext.Lots
                .Where(x => x.Id == lotId && x.Status == requiredStatus)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(lot => lot.Status, newStatus)
                    .SetProperty(lot => lot.LastUpdatedDate, DateTime.UtcNow), ct);
        }

        public async Task<IEnumerable<long>> GetLotIdsByStatus(LotStatus status, DateTime date, CancellationToken ct)
        {
            return await dbContext.Lots
                .AsNoTracking()
                .Where(x => x.Status == status && x.EndAt < date)
                .Select(x => x.Id)
                .ToListAsync(ct);
        }

        public async Task<LotShowCaseResponce> GetLotsShowcaseAsync(int page, int pageSize, CancellationToken ct)
        {
            try
            {
                IQueryable<Lot> query = dbContext.Lots
                .AsNoTracking()
                .Where(x => x.Status == LotStatus.Active && x.ModerationStatus == ModerationStatus.Approved);

                int totalCount = await query.CountAsync(ct);

                List<Lot> lots = await query
                    .OrderByDescending(x => x.CreatedDate)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Include(x => x.User)
                    .Include(x => x.Bets)
                    .Include(x => x.Images!.Where(image => image.IsCover))
                    .AsSplitQuery()
                    .ToListAsync(ct);

                return new LotShowCaseResponce
                {
                    Lots = lots.Select(LotMapper.ToLotShowcaseDto).ToArray(),
                    TotalCount = totalCount,
                };

            }
            catch (Exception ex)
            {
                // Логирование ошибки
                Console.WriteLine($"Ошибка при получении лотов: {ex.Message}");
                throw;
            }
        }
    }
}
