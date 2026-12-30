using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OtusWebAuction.BL.Interfaces.Lot;
using OtusWebAuction.BL.Lots.Dto;
using OtusWebAuction.BL.Lots.Request;
using OtusWebAuction.BL.Lots.Responce;
using OtusWebAuction.Contracts.Enums;
using OtusWebAuction.Domain.Enums;
using OtusWebAuction.Security;

namespace OtusWebAuction.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class LotController(ILotHandler lotHandler, ILogger<LotController> logger) : ControllerBase
    {
        /// <summary>
        /// Создать лот аукциона
        /// </summary>
        /// <param name="request">запрос</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>данные о созданном лоте</returns>
        [Authorize]
        [HttpPost("CreateLot")]
        [Consumes("application/json")]
        public async Task<ActionResult<LotDto>> CreateLot(CreateLotRequest request, CancellationToken ct)
        {
            if (User.GetUserId() is not { } sellerId)
            {
                logger.LogWarning("CreateLot отклонён: в токене нет корректного sub");
                return Unauthorized();
            }

            LotResultDto result = await lotHandler.CreateLot(request, [], null, sellerId, ct);
            return result.Status switch
            {
                LotResultStatus.Created => StatusCode(StatusCodes.Status201Created, result.Response),
                _ => ToError(result)
            };
        }

        /// <summary>
        /// Создать лот вместе с изображениями. Лот, обложка и публикация сохраняются одной операцией.
        /// </summary>
        /// <param name="request">данные лота</param>
        /// <param name="files">файлы изображений</param>
        /// <param name="coverIndex">индекс файла в files, который станет обложкой</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>данные созданного лота</returns>
        [Authorize]
        [HttpPost("CreateLot")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(52_428_800)]
        [RequestFormLimits(MultipartBodyLengthLimit = 52_428_800)]
        public async Task<ActionResult<LotDto>> CreateLotWithImages(
            [FromForm] CreateLotRequest request,
            [FromForm] List<IFormFile>? files,
            [FromForm] int? coverIndex,
            CancellationToken ct)
        {
            if (User.GetUserId() is not { } sellerId)
            {
                logger.LogWarning("CreateLot отклонён: в токене нет корректного sub");
                return Unauthorized();
            }

            List<Stream> streams = [];
            try
            {
                List<LotImageUpload> uploads = MapUploads(files, streams);
                LotResultDto result = await lotHandler.CreateLot(request, uploads, coverIndex, sellerId, ct);
                return result.Status switch
                {
                    LotResultStatus.Created => StatusCode(StatusCodes.Status201Created, result.Response),
                    _ => ToError(result)
                };
            }
            finally
            {
                foreach (Stream stream in streams)
                {
                    await stream.DisposeAsync();
                }
            }
        }

        /// <summary>
        /// Получить витрину активных лотов
        /// </summary>
        /// <param name="page">номер страницы</param>
        /// <param name="pageSize">размер страницы</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>страница витрины и общее число лотов</returns>
        [AllowAnonymous]
        [HttpGet("GetLotsShowcase")]
        public async Task<ActionResult<LotShowCaseResponce>> GetLotsShowcase(int page, int pageSize, CancellationToken ct)
        {
            LotShowCaseResponce result = await lotHandler.GetLotsShowcase(page, pageSize, ct);

            return Ok(result);
        }

        /// <summary>
        /// Обновить данные лота
        /// </summary>
        /// <param name="id">идентификатор лота</param>
        /// <param name="request">обновленные данные</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>обновлённые данные лота</returns>
        [Authorize]
        [HttpPatch("UpdateLot/{id:long}")]
        public async Task<ActionResult<LotDto>> UpdateLot(long id, UpdateLotRequest request, CancellationToken ct)
        {
            if (User.GetUserId() is not { } sellerId)
            {
                logger.LogWarning("UpdateLot отклонён: в токене нет корректного sub");
                return Unauthorized();
            }

            LotResultDto result = await lotHandler.UpdateLot(id, request, sellerId, ct);
            return result.Status switch
            {
                LotResultStatus.Updated => Ok(result.Response),
                _ => ToError(result)
            };
        }

        /// <summary>
        /// Удалить черновик лота и его изображения
        /// </summary>
        /// <param name="id">идентификатор лота</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>пустой ответ при успешном удалении</returns>
        [Authorize]
        [HttpDelete("DeleteLot/{id:long}")]
        public async Task<IActionResult> DeleteLot(long id, CancellationToken ct)
        {
            if (User.GetUserId() is not { } sellerId)
            {
                logger.LogWarning("DeleteLot отклонён: в токене нет корректного sub");
                return Unauthorized();
            }

            LotResultDto result = await lotHandler.DeleteLot(id, sellerId, ct);
            return result.Status switch
            {
                LotResultStatus.Deleted => NoContent(),
                _ => ToError(result)
            };
        }

        /// <summary>
        /// Отправить лот на модерацию
        /// </summary>
        /// <param name="id">идентификатор лота</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>данные лота после отправки на модерацию</returns>
        [Authorize]
        [HttpPost("SendToModerate/{id:long}")]
        public async Task<IActionResult> SendToModerate(long id, CancellationToken ct)
        {
            if (User.GetUserId() is not { } sellerId)
            {
                logger.LogWarning("SendToModerate отклонён: в токене нет корректного sub");
                return Unauthorized();
            }

            LotResultDto result = await lotHandler.SendToModerate(id, sellerId, ct);
            return result.Status switch
            {
                LotResultStatus.SentToModerate => Ok(result.Response),
                _ => ToError(result)
            };
        }

        /// <summary>
        /// Одобрить лот, находящийся на модерации
        /// </summary>
        /// <param name="id">идентификатор лота</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>данные одобренного лота</returns>
        [Authorize(Roles = nameof(UserRole.Admin))]
        [HttpPost("ApproveModerate/{id:long}")]
        public async Task<IActionResult> ApproveModerate(long id, CancellationToken ct)
        {
            LotResultDto result = await lotHandler.ApproveModerate(id, ct);
            return result.Status switch
            {
                LotResultStatus.Approved => Ok(result.Response),
                _ => ToError(result)
            };
        }

        /// <summary>
        /// Получить карточку лота. Публичный лот доступен без входа, черновик — только продавцу.
        /// </summary>
        /// <param name="id">идентификатор лота</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>данные лота и список изображений</returns>
        [AllowAnonymous]
        [HttpGet("GetLot/{id:long}")]
        public async Task<ActionResult<LotDto>> GetLot(long id, CancellationToken ct)
        {
            LotResultDto result = await lotHandler.GetLot(id, User.GetUserId(), ct);
            return result.Status switch
            {
                LotResultStatus.Found => Ok(result.Response),
                _ => ToError(result)
            };
        }

        /// <summary>
        /// Загрузить изображения лота. Обложка задаётся полем coverIndex.
        /// </summary>
        /// <param name="lotId">идентификатор лота</param>
        /// <param name="files">файлы изображений</param>
        /// <param name="coverIndex">индекс файла в files, который станет обложкой</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>данные лота с обновлённой галереей</returns>
        [Authorize]
        [HttpPost("UploadImages/{lotId:long}")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(52_428_800)]
        [RequestFormLimits(MultipartBodyLengthLimit = 52_428_800)]
        public async Task<ActionResult<LotDto>> UploadImages(
            long lotId,
            [FromForm] List<IFormFile>? files,
            [FromForm] int? coverIndex,
            CancellationToken ct)
        {
            if (User.GetUserId() is not { } sellerId)
            {
                logger.LogWarning("UploadImages отклонён: в токене нет корректного sub");

                return Unauthorized();
            }

            List<Stream> streams = [];
            try
            {
                List<LotImageUpload> uploads = MapUploads(files, streams);

                LotResultDto result = await lotHandler.UploadImages(lotId, uploads, coverIndex, sellerId, ct);

                return result.Status switch
                {
                    LotResultStatus.Updated => Ok(result.Response),
                    _ => ToError(result)
                };
            }
            finally
            {
                foreach (Stream stream in streams)
                {
                    await stream.DisposeAsync();
                }
            }
        }

        /// <summary>
        /// Назначить изображение обложкой лота
        /// </summary>
        /// <param name="lotId">идентификатор лота</param>
        /// <param name="imageId">идентификатор изображения</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>данные лота с новой обложкой</returns>
        [Authorize]
        [HttpPost("SetCoverImage/{lotId:long}/{imageId:long}")]
        public async Task<ActionResult<LotDto>> SetCoverImage(long lotId, long imageId, CancellationToken ct)
        {
            if (User.GetUserId() is not { } sellerId)
            {
                logger.LogWarning("SetCoverImage отклонён: в токене нет корректного sub");

                return Unauthorized();
            }

            LotResultDto result = await lotHandler.SetCoverImage(lotId, imageId, sellerId, ct);

            return result.Status switch
            {
                LotResultStatus.Updated => Ok(result.Response),
                _ => ToError(result)
            };
        }

        /// <summary>
        /// Удалить изображение лота. Если удалена обложка, ею становится следующая картинка по SortOrder.
        /// </summary>
        /// <param name="lotId">идентификатор лота</param>
        /// <param name="imageId">идентификатор изображения</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>данные лота после удаления изображения</returns>
        [Authorize]
        [HttpDelete("DeleteImage/{lotId:long}/{imageId:long}")]
        public async Task<ActionResult<LotDto>> DeleteImage(long lotId, long imageId, CancellationToken ct)
        {
            if (User.GetUserId() is not { } sellerId)
            {
                logger.LogWarning("DeleteImage отклонён: в токене нет корректного sub");

                return Unauthorized();
            }

            LotResultDto result = await lotHandler.DeleteImage(lotId, imageId, sellerId, ct);

            return result.Status switch
            {
                LotResultStatus.Updated => Ok(result.Response),
                _ => ToError(result)
            };
        }

        /// <summary>
        /// Получить файл изображения лота. Картинки публичного лота доступны без входа, черновик — только продавцу.
        /// </summary>
        /// <param name="imageId">идентификатор изображения</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>содержимое изображения</returns>
        [AllowAnonymous]
        [HttpGet("GetImage/{imageId:long}")]
        public async Task<IActionResult> GetImage(long imageId, CancellationToken ct)
        {
            LotImageFileResult result = await lotHandler.GetImage(imageId, User.GetUserId(), ct);

            return result.Status switch
            {
                LotResultStatus.Found when result.Content is not null => File(
                    result.Content,
                    result.ContentType ?? "application/octet-stream"),
                LotResultStatus.NotFound => NotFound(result.Message),
                LotResultStatus.NotOwner => StatusCode(StatusCodes.Status403Forbidden, result.Message),
                _ => BadRequest(result.Message)
            };
        }

        /// <summary>
        /// Отклонить лот, находящийся на модерации
        /// </summary>
        /// <param name="id">идентификатор лота</param>
        /// <param name="ct">токен отмены</param>
        /// <returns>данные отклонённого лота</returns>
        [Authorize(Roles = nameof(UserRole.Admin))]
        [HttpPost("RejectLot/{id:long}")]
        public async Task<IActionResult> RejectLot(long id, CancellationToken ct)
        {
            LotResultDto result = await lotHandler.RejectLot(id, ct);
            return result.Status switch
            {
                LotResultStatus.Rejected => Ok(result.Response),
                _ => ToError(result)
            };
        }

        private static List<LotImageUpload> MapUploads(List<IFormFile>? files, List<Stream> streams)
        {
            List<LotImageUpload> uploads = [];
            foreach (IFormFile file in files ?? [])
            {
                Stream stream = file.OpenReadStream();
                streams.Add(stream);
                uploads.Add(new LotImageUpload
                {
                    Content = stream,
                    ContentType = file.ContentType ?? string.Empty,
                    Length = file.Length
                });
            }

            return uploads;
        }

        private ObjectResult ToError(LotResultDto result) => result.Status switch
        {
            LotResultStatus.NotFound => NotFound(result.Message),
            LotResultStatus.NotOwner => StatusCode(StatusCodes.Status403Forbidden, result.Message),
            _ => BadRequest(result.Message)
        };
    }
}
