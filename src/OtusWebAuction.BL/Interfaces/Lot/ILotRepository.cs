using OtusWebAuction.BL.Lots.Dto;
using OtusWebAuction.BL.Lots.Request;
using OtusWebAuction.BL.Lots.Responce;
using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.BL.Interfaces.Lot
{
    public interface ILotRepository
    {
        Task<LotDto?> GetByIdAsync(long id, CancellationToken ct);
        Task<bool> ExistsAsync(long id, CancellationToken ct);
        Task<LotDto> CreateLotAsync(CreateLotRequest request, Guid sellerId, LotStatus initialStatus, CancellationToken ct);

        /// <summary>
        /// Выполняет действие в транзакции БД и фиксирует её, только если <paramref name="shouldCommit"/> вернул true.
        /// </summary>
        Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> action,
            Func<TResult, bool> shouldCommit,
            CancellationToken ct);
        Task<LotDto?> UpdateLotAsync(long id, UpdateLotRequest request, CancellationToken ct);
        Task<bool> DeleteLotAsync(long id, CancellationToken ct);
        Task<LotDto?> SendToModerateAsync(long id, CancellationToken ct);
        Task<LotDto?> ApproveModerate(long id, CancellationToken ct);
        Task<LotDto?> RejectLotAsync(long id, CancellationToken ct);
        Task<bool> CategoryExistsAsync(int categoryId, CancellationToken ct);
        Task<bool> HasBetsAsync(long lotId, CancellationToken ct);
        Task<LotStatus?> GetLotStatusById(long lotId, CancellationToken ct);
        Task ChangeLotStatus(long lotId, LotStatus newStatus, CancellationToken ct);

        /// <summary>
        /// Меняет статус, только если лот сейчас в <paramref name="requiredStatus"/>.
        /// Возвращает число обновлённых строк.
        /// </summary>
        Task<int> ChangeLotStatusFrom(long lotId, LotStatus requiredStatus, LotStatus newStatus, CancellationToken ct);
        Task<IEnumerable<long>> GetLotIdsByStatus(LotStatus status, DateTime date, CancellationToken ct);
        Task<LotShowCaseResponce> GetLotsShowcaseAsync(int page, int pageSize, CancellationToken ct);
        Task<int> CountImagesAsync(long lotId, CancellationToken ct);
        Task<bool> HasCoverAsync(long lotId, CancellationToken ct);
        Task<IReadOnlyList<string>> GetImageObjectKeysAsync(long lotId, CancellationToken ct);
        Task<LotDto?> AddImagesAsync(long lotId, IReadOnlyList<NewLotImage> images, CancellationToken ct);
        Task<LotDto?> SetCoverImageAsync(long lotId, long imageId, CancellationToken ct);
        Task<string?> DeleteImageAsync(long lotId, long imageId, CancellationToken ct);
        Task<LotImageAccessDto?> GetImageAccessAsync(long imageId, CancellationToken ct);
    }
}
