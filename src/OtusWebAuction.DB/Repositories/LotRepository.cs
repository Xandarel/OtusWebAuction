using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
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

        public async Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> action,
            Func<TResult, bool> shouldCommit,
            CancellationToken ct)
        {
            IExecutionStrategy strategy = dbContext.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                dbContext.ChangeTracker.Clear();
                await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(ct);
                try
                {
                    TResult result = await action(ct);
                    if (shouldCommit(result))
                    {
                        await transaction.CommitAsync(ct);
                    }
                    else
                    {
                        await transaction.RollbackAsync(ct);
                        dbContext.ChangeTracker.Clear();
                    }

                    return result;
                }
                catch
                {
                    await transaction.RollbackAsync(ct);
                    dbContext.ChangeTracker.Clear();
                    throw;
                }
            });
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

            List<LotImage> images = await dbContext.LotImages
                .Where(image => image.LotId == id)
                .ToListAsync(ct);
            dbContext.LotImages.RemoveRange(images);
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

        public Task<int> CountImagesAsync(long lotId, CancellationToken ct) =>
            dbContext.LotImages.CountAsync(image => image.LotId == lotId, ct);

        public Task<bool> HasCoverAsync(long lotId, CancellationToken ct) =>
            dbContext.LotImages.AnyAsync(image => image.LotId == lotId && image.IsCover, ct);

        public async Task<IReadOnlyList<string>> GetImageObjectKeysAsync(long lotId, CancellationToken ct) =>
            await dbContext.LotImages
                .AsNoTracking()
                .Where(image => image.LotId == lotId)
                .Select(image => image.ObjectKey)
                .ToListAsync(ct);

        public async Task<LotDto?> AddImagesAsync(long lotId, IReadOnlyList<NewLotImage> images, CancellationToken ct)
        {
            Lot? lot = await dbContext.Lots
                .Include(x => x.Images)
                .FirstOrDefaultAsync(x => x.Id == lotId, ct);
            if (lot is null)
            {
                return null;
            }

            int sortOrder = lot.Images is { Count: > 0 }
                ? lot.Images.Max(image => image.SortOrder) + 1
                : 0;
            DateTime now = DateTime.UtcNow;
            List<LotImage> created = [];
            foreach (NewLotImage image in images)
            {
                LotImage entity = new()
                {
                    LotId = lotId,
                    ObjectKey = image.ObjectKey,
                    ContentType = image.ContentType,
                    IsCover = false,
                    SortOrder = sortOrder++,
                    CreatedDate = now
                };
                dbContext.LotImages.Add(entity);
                created.Add(entity);
            }

            await dbContext.SaveChangesAsync(ct);

            NewLotImage? cover = images.FirstOrDefault(image => image.IsCover);
            if (cover is not null)
            {
                LotImage coverEntity = created[images.ToList().IndexOf(cover)];
                await SetCoverAsync(lotId, coverEntity.Id, ct);
            }

            return await GetByIdAsync(lotId, ct);
        }

        public async Task<LotDto?> SetCoverImageAsync(long lotId, long imageId, CancellationToken ct)
        {
            bool updated = await SetCoverAsync(lotId, imageId, ct);
            if (!updated)
            {
                return null;
            }

            return await GetByIdAsync(lotId, ct);
        }

        public async Task<string?> DeleteImageAsync(long lotId, long imageId, CancellationToken ct)
        {
            List<LotImage> images = await dbContext.LotImages
                .Where(image => image.LotId == lotId)
                .OrderBy(image => image.SortOrder)
                .ThenBy(image => image.Id)
                .ToListAsync(ct);
            LotImage? image = images.FirstOrDefault(item => item.Id == imageId);
            if (image is null)
            {
                return null;
            }

            bool wasCover = image.IsCover;
            string objectKey = image.ObjectKey;
            dbContext.LotImages.Remove(image);
            await dbContext.SaveChangesAsync(ct);

            if (wasCover)
            {
                LotImage? next = images.FirstOrDefault(item => item.Id != imageId);
                if (next is not null)
                {
                    next.IsCover = true;
                    await dbContext.SaveChangesAsync(ct);
                }
            }

            return objectKey;
        }

        public async Task<LotImageAccessDto?> GetImageAccessAsync(long imageId, CancellationToken ct)
        {
            LotImage? image = await dbContext.LotImages
                .AsNoTracking()
                .Include(item => item.Lot)
                .FirstOrDefaultAsync(item => item.Id == imageId, ct);
            if (image?.Lot is null)
            {
                return null;
            }

            return new LotImageAccessDto
            {
                ObjectKey = image.ObjectKey,
                ContentType = image.ContentType,
                IsCover = image.IsCover,
                LotStatus = image.Lot.Status,
                ModerationStatus = image.Lot.ModerationStatus,
                SellerId = image.Lot.SellerId
            };
        }

        private async Task<bool> SetCoverAsync(long lotId, long imageId, CancellationToken ct)
        {
            LotImage? image = await dbContext.LotImages
                .FirstOrDefaultAsync(item => item.LotId == lotId && item.Id == imageId, ct);
            if (image is null)
            {
                return false;
            }

            await dbContext.LotImages
                .Where(item => item.LotId == lotId && item.IsCover)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.IsCover, false), ct);
            dbContext.ChangeTracker.Clear();

            LotImage? current = await dbContext.LotImages
                .FirstOrDefaultAsync(item => item.LotId == lotId && item.Id == imageId, ct);
            if (current is null)
            {
                return false;
            }

            current.IsCover = true;
            await dbContext.SaveChangesAsync(ct);
            return true;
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
