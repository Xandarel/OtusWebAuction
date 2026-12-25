using Microsoft.Extensions.Logging;
using OtusWebAuction.BL.Interfaces.Lot;
using OtusWebAuction.BL.Interfaces.User;
using OtusWebAuction.BL.Lots.Dto;
using OtusWebAuction.BL.Lots.Request;
using OtusWebAuction.BL.Lots.Responce;
using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.BL.Lots
{
    public sealed class LotHandler(
        ILotRepository lotRepository,
        IUserRepository userRepository,
        LotStateMachineHandler stateMachine,
        ILogger<LotHandler> logger) : ILotHandler
    {
        public async Task<LotResultDto> GetLot(long id, CancellationToken ct)
        {
            LotDto? lot = await lotRepository.GetByIdAsync(id, ct);
            if (lot is null)
            {
                return NotFound(id);
            }

            return new LotResultDto
            {
                Status = LotResultStatus.Found,
                Response = lot
            };
        }

        public async Task<LotResultDto> CreateLot(CreateLotRequest request, Guid sellerId, CancellationToken ct)
        {
            PriceCheck prices = ValidateForCreate(
                request.StartPrice,
                request.BuyoutPrice,
                request.MinStep,
                request.EndAt,
                !string.IsNullOrWhiteSpace(request.Name),
                request.CategoryId is > 0);
            if (prices.Error is not null)
            {
                logger.LogWarning("CreateLot отклонён: некорректные данные от пользователя {userId}: {error}", sellerId, prices.Error);

                return new LotResultDto
                {
                    Status = LotResultStatus.InvalidData,
                    Message = prices.Error
                };
            }

            request.StartPrice = prices.StartPrice;
            request.BuyoutPrice = prices.BuyoutPrice;
            request.MinStep = prices.MinStep;

            if (request.CategoryId is int categoryId
                && !await lotRepository.CategoryExistsAsync(categoryId, ct))
            {
                logger.LogWarning("CreateLot отклонён: категория с id {categoryId} не найдена", categoryId);

                return new LotResultDto
                {
                    Status = LotResultStatus.InvalidData,
                    Message = $"Категория с id {categoryId} не найдена."
                };
            }

            await userRepository.EnsureExistsAsync(sellerId, ct);

            LotDto lot = await lotRepository.CreateLotAsync(request, sellerId, stateMachine.InitialStatus, ct);
            if (prices.CanActivate)
            {
                LotStatus? published = await stateMachine.Publish(lot.Id, ct);
                if (published == LotStatus.Active)
                {
                    lot.Status = published.Value;
                }
                else
                {
                    logger.LogWarning(
                        "Лот {lotId} оставлен черновиком: переход в Published не подтверждён",
                        lot.Id);
                }
            }

            logger.LogInformation(
                "Лот {lotId} создан пользователем {userId} в статусе {status}",
                lot.Id,
                sellerId,
                lot.Status);

            return new LotResultDto
            {
                Status = LotResultStatus.Created,
                Response = lot
            };
        }

        public async Task<LotResultDto> UpdateLot(long id, UpdateLotRequest request, Guid sellerId, CancellationToken ct)
        {
            LotDto? lot = await lotRepository.GetByIdAsync(id, ct);
            if (lot is null)
            {
                logger.LogWarning("UpdateLot отклонён: лот {lotId} не найден", id);

                return NotFound(id);
            }

            //TODO добавить возможность редактирования админом
            if (lot.SellerId != sellerId)
            {
                logger.LogWarning("UpdateLot отклонён: пользователь {userId} не является владельцем лота {lotId}", sellerId, id);

                return new LotResultDto
                {
                    Status = LotResultStatus.NotOwner,
                    Message = "Редактировать лот может только его продавец."
                };
            }

            if (await lotRepository.HasBetsAsync(id, ct)
                && (IsChanged(request.StartPrice, lot.StartPrice) || IsChanged(request.EndAt, lot.EndAt)))
            {
                logger.LogWarning("UpdateLot отклонён: у лота {lotId} уже есть ставки", id);
                return new LotResultDto
                {
                    Status = LotResultStatus.InvalidData,
                    Message = "Нельзя изменить стартовую цену и дату окончания: по лоту уже есть ставки."
                };
            }

            PriceCheck prices = ValidatePrices(
                request.StartPrice ?? lot.StartPrice,
                request.BuyoutPrice ?? lot.BuyoutPrice,
                request.MinStep ?? lot.MinStep,
                request.EndAt ?? lot.EndAt,
                !string.IsNullOrWhiteSpace(request.Name ?? lot.Name),
                (request.CategoryId ?? lot.CategoryId) is > 0);
            if (prices.Error is not null)
            {
                logger.LogWarning("UpdateLot отклонён: некорректные данные от пользователя {userId}: {error}", sellerId, prices.Error);
                return new LotResultDto
                {
                    Status = LotResultStatus.InvalidData,
                    Message = prices.Error
                };
            }

            if (request.CategoryId is not null
                && !await lotRepository.CategoryExistsAsync(request.CategoryId.Value, ct))
            {
                logger.LogWarning("UpdateLot отклонён: категория с id {categoryId} не найдена", request.CategoryId.Value);

                return new LotResultDto
                {
                    Status = LotResultStatus.InvalidData,
                    Message = $"Категория с id {request.CategoryId} не найдена."
                };
            }

            LotDto? updated = await lotRepository.UpdateLotAsync(id, request, ct);
            if (updated is null)
            {
                logger.LogWarning("UpdateLot отклонён: лот {lotId} не найден при обновлении", id);

                return NotFound(id);
            }

            logger.LogInformation("Лот {lotId} обновлён пользователем {userId}", id, sellerId);

            return new LotResultDto
            {
                Status = LotResultStatus.Updated,
                Response = updated
            };
        }

        public async Task<LotResultDto> DeleteLot(long id, Guid sellerId, CancellationToken ct)
        {
            LotDto? lot = await lotRepository.GetByIdAsync(id, ct);
            if (lot is null)
            {
                logger.LogWarning("DeleteLot отклонён: лот {lotId} не найден", id);

                return NotFound(id);
            }

            //TODO Добавить возможность удаления админом
            if (lot.SellerId != sellerId)
            {
                logger.LogWarning("DeleteLot отклонён: пользователь {userId} не является владельцем лота {lotId}", sellerId, id);

                return new LotResultDto
                {
                    Status = LotResultStatus.NotOwner,
                    Message = "Удалить лот может только его продавец."
                };
            }

            LotStatus? newStatus = await stateMachine.Delete(id, ct);
            if (newStatus != LotStatus.Deleted)
            {
                logger.LogWarning("DeleteLot отклонён: лот {lotId} нельзя перевести в удалён", id);

                return new LotResultDto
                {
                    Status = LotResultStatus.InvalidData,
                    Message = "Удалить можно только черновик."
                };
            }

            bool deleted = await lotRepository.DeleteLotAsync(id, ct);
            if (!deleted)
            {
                logger.LogWarning("DeleteLot отклонён: лот {lotId} не найден при скрытии", id);

                return NotFound(id);
            }

            logger.LogInformation("Лот {lotId} удалён пользователем {userId}", id, sellerId);

            return new LotResultDto
            {
                Status = LotResultStatus.Deleted
            };
        }

        // TODO Определять роль пользователя - это должен делать только продавец
        public async Task<LotResultDto> SendToModerate(long id, Guid sellerId, CancellationToken ct)
        {
            LotDto? lot = await lotRepository.GetByIdAsync(id, ct);
            if (lot is null)
            {
                logger.LogWarning("SendToModerate отклонён: лот {lotId} не найден", id);

                return NotFound(id);
            }

            if (lot.SellerId != sellerId)
            {
                logger.LogWarning("SendToModerate отклонён: пользователь {userId} не является владельцем лота {lotId}",
                    sellerId, id);

                return new LotResultDto
                {
                    Status = LotResultStatus.NotOwner,
                    Message = "Отправить лот на модерацию может только его продавец."
                };
            }

            if (lot.ModerationStatus is ModerationStatus.Moderating or ModerationStatus.Approved)
            {
                logger.LogWarning("SendToModerate отклонён: лот {lotId} уже отправлен на модерацию или прошёл её",
                    id);

                return new LotResultDto
                {
                    Status = LotResultStatus.InvalidData,
                    Message = "Лот уже отправлен на модерацию или прошёл её."
                };
            }

            LotDto? updated = await lotRepository.SendToModerateAsync(id, ct);
            if (updated is null)
            {
                logger.LogWarning("SendToModerate отклонён: лот {lotId} не найден при обновлении", id);

                return NotFound(id);
            }

            logger.LogInformation("Лот {lotId} отправлен на модерацию пользователем {userId}", id, sellerId);

            return new LotResultDto
            {
                Status = LotResultStatus.SentToModerate,
                Response = updated
            };
        }

        // TODO Тут можно прикрутить отправку сообщения в кафку, чтобы оповестить продавца о прохождении лотом модерации
        // TODO Определять роль пользователя - это должен делать только админ или модератор 
        public async Task<LotResultDto> ApproveModerate(long id, CancellationToken ct)
        {
            LotDto? lot = await lotRepository.GetByIdAsync(id, ct);
            if (lot is null)
            {
                logger.LogWarning("ApproveModerate отклонён: лот {lotId} не найден", id);

                return NotFound(id);
            }

            if (lot.ModerationStatus != ModerationStatus.Moderating)
            {
                logger.LogWarning("ApproveModerate отклонён: лот {lotId} не находится на модерации", id);

                return new LotResultDto
                {
                    Status = LotResultStatus.InvalidData,
                    Message = "Одобрить можно только лот, находящийся на модерации."
                };
            }

            LotDto? updated = await lotRepository.ApproveModerate(id, ct);
            if (updated is null)
            {
                logger.LogWarning("ApproveModerate отклонён: лот {lotId} не найден при обновлении", id);

                return NotFound(id);
            }

            logger.LogInformation("Лот {lotId} одобрен", id);

            return new LotResultDto
            {
                Status = LotResultStatus.Approved,
                Response = updated
            };
        }

        // TODO Тут можно прикрутить отправку сообщения в кафку, чтобы оповестить продавца об отклонении лота
        // TODO Определять роль пользователя - это должен делать только админ или модератор
        public async Task<LotResultDto> RejectLot(long id, CancellationToken ct)
        {
            LotDto? lot = await lotRepository.GetByIdAsync(id, ct);
            if (lot is null)
            {
                logger.LogWarning("RejectLot отклонён: лот {lotId} не найден", id);

                return NotFound(id);
            }

            if (lot.ModerationStatus != ModerationStatus.Moderating)
            {
                logger.LogWarning("RejectLot отклонён: лот {lotId} не находится на модерации", id);

                return new LotResultDto
                {
                    Status = LotResultStatus.InvalidData,
                    Message = "Отклонить можно только лот, находящийся на модерации."
                };
            }

            LotDto? updated = await lotRepository.RejectLotAsync(id, ct);
            if (updated is null)
            {
                logger.LogWarning("RejectLot отклонён: лот {lotId} не найден при обновлении", id);

                return NotFound(id);
            }

            logger.LogInformation("Лот {lotId} отклонён", id);

            return new LotResultDto
            {
                Status = LotResultStatus.Rejected,
                Response = updated
            };
        }

        private static LotResultDto NotFound(long id) => new()
        {
            Status = LotResultStatus.NotFound,
            Message = $"Лот с id {id} не найден."
        };

        private readonly record struct PriceCheck(
            string? Error,
            bool CanActivate,
            decimal? StartPrice = null,
            decimal? BuyoutPrice = null,
            decimal? MinStep = null);

        private static bool IsChanged<T>(T? requested, T? current)
            where T : struct =>
            requested is not null && !requested.Value.Equals(current);

        private static decimal? ProvidedPrice(decimal? price) => price is > 0 ? price : null;

        private static PriceCheck ValidateForCreate(
            decimal? startPrice,
            decimal? buyoutPrice,
            decimal? minStep,
            DateTime? endAt,
            bool hasName,
            bool hasCategory)
        {
            decimal? start = ProvidedPrice(startPrice);
            decimal? buyout = ProvidedPrice(buyoutPrice);
            decimal? step = ProvidedPrice(minStep);

            string? error = null;
            if (startPrice is < 0)
            {
                error = "Стартовая цена должна быть больше нуля.";
            }
            else if (minStep is < 0)
            {
                error = "Минимальное повышение ставки должно быть больше нуля.";
            }
            else if (buyoutPrice is < 0)
            {
                error = "Цена выкупа должна быть больше нуля.";
            }
            else if (endAt is not null && endAt <= DateTime.UtcNow)
            {
                error = "Дата окончания торгов должна быть в будущем.";
            }
            else if (start is not null && buyout is not null && buyout < start)
            {
                error = "Цена выкупа не может быть меньше стартовой цены.";
            }

            bool canActivate = error is null
                && hasName
                && hasCategory
                && start is not null
                && buyout is not null
                && step is not null
                && endAt > DateTime.UtcNow;

            return new PriceCheck(error, canActivate, start, buyout, step);
        }

        private static PriceCheck ValidatePrices(
            decimal? startPrice,
            decimal? buyoutPrice,
            decimal? minStep,
            DateTime? endAt,
            bool hasName,
            bool hasCategory)
        {
            string? error = null;
            if (startPrice is not null && startPrice <= 0)
            {
                error = "Стартовая цена должна быть больше нуля.";
            }
            else if (minStep is not null && minStep <= 0)
            {
                error = "Минимальное повышение ставки должно быть больше нуля.";
            }
            else if (buyoutPrice is not null && buyoutPrice <= 0)
            {
                error = "Цена выкупа должна быть больше нуля.";
            }
            else if (endAt is not null && endAt <= DateTime.UtcNow)
            {
                error = "Дата окончания торгов должна быть в будущем.";
            }
            else if (startPrice is not null
                && buyoutPrice is not null
                && buyoutPrice < startPrice)
            {
                error = "Цена выкупа не может быть меньше стартовой цены.";
            }

            bool canActivate = error is null
                && hasName
                && hasCategory
                && startPrice is > 0
                && buyoutPrice is > 0
                && minStep is > 0
                && endAt > DateTime.UtcNow;

            return new PriceCheck(error, canActivate);
        }

        public async Task<LotShowCaseResponce> GetLotsShowcase(int page, int pageSize, CancellationToken ct)
        {
            try
            {
                LotShowCaseResponce items = await lotRepository.GetLotsShowcaseAsync(page, pageSize, ct);

                return items;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка при получении витрины лотов");

                return new LotShowCaseResponce
                {
                    Lots = Array.Empty<LotShowcaseDto>(),
                    TotalCount = 0
                };
            }
        }
    }
}
