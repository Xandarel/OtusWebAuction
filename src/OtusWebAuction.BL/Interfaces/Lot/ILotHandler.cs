using OtusWebAuction.BL.Lots.Dto;
using OtusWebAuction.BL.Lots.Request;
using OtusWebAuction.BL.Lots.Responce;

namespace OtusWebAuction.BL.Interfaces.Lot
{
    public interface ILotHandler
    {
        Task<LotResultDto> ApproveModerate(long id, CancellationToken ct);
        Task<LotResultDto> CreateLot(
            CreateLotRequest request,
            IReadOnlyList<LotImageUpload> files,
            int? coverIndex,
            Guid sellerId,
            CancellationToken ct);
        Task<LotResultDto> DeleteLot(long id, Guid sellerId, CancellationToken ct);
        Task<LotResultDto> GetLot(long id, Guid? viewerId, CancellationToken ct);
        Task<LotResultDto> UploadImages(long lotId, IReadOnlyList<LotImageUpload> files, int? coverIndex, Guid sellerId, CancellationToken ct);
        Task<LotResultDto> SetCoverImage(long lotId, long imageId, Guid sellerId, CancellationToken ct);
        Task<LotResultDto> DeleteImage(long lotId, long imageId, Guid sellerId, CancellationToken ct);
        Task<LotImageFileResult> GetImage(long imageId, Guid? viewerId, CancellationToken ct);
        Task<LotShowCaseResponce> GetLotsShowcase(int page, int pageSize, CancellationToken ct);
        Task<LotResultDto> RejectLot(long id, CancellationToken ct);
        Task<LotResultDto> SendToModerate(long id, Guid sellerId, CancellationToken ct);
        Task<LotResultDto> UpdateLot(long id, UpdateLotRequest request, Guid sellerId, CancellationToken ct);
    }
}