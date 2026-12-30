using Microsoft.Extensions.Logging;
using OtusWebAuction.BL.Bets.Dto;
using OtusWebAuction.BL.Interfaces.Bet;
using OtusWebAuction.BL.Interfaces.Lot;
using OtusWebAuction.BL.Lots.Dto;
using OtusWebAuction.Domain.Bets;
using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.BL.Bets
{
    public sealed class BetHandler(
        IBetRepository betRepository,
        ILotRepository lotRepository,
        ILogger<BetHandler> logger) : IBetHandler
    {
        public async Task<BetResultDto> GetBet(long id, CancellationToken ct)
        {
            BetDto? bet = await betRepository.GetByIdAsync(id, ct);
            if (bet is null)
            {
                return NotFound(id);
            }

            return new BetResultDto
            {
                Status = BetResultStatus.Found,
                Response = bet
            };
        }

        public async Task<BetResultDto> GetBetsByLot(long lotId, CancellationToken ct)
        {
            if (!await lotRepository.ExistsAsync(lotId, ct))
            {
                logger.LogWarning("GetBetsByLot отклонён: лот {lotId} не найден", lotId);
                return new BetResultDto
                {
                    Status = BetResultStatus.NotFound,
                    Message = $"Лот с id {lotId} не найден."
                };
            }

            IReadOnlyList<BetDto> bets = await betRepository.GetByLotIdAsync(lotId, ct);
            return new BetResultDto
            {
                Status = BetResultStatus.Found,
                Items = bets
            };
        }

        public async Task<BetResultDto> CreateBet(CreateBetRequest request, Guid customerId, CancellationToken ct)
        {
            if (request.AmountRate <= 0)
            {
                logger.LogWarning("CreateBet отклонён: некорректная сумма от пользователя {userId}", customerId);
                return new BetResultDto
                {
                    Status = BetResultStatus.InvalidData,
                    Message = "Сумма ставки должна быть больше нуля."
                };
            }

            return await lotRepository.ExecuteInTransactionAsync(
                async innerCt =>
                {
                    bool locked = await betRepository.LockLotAsync(request.LotId, innerCt);
                    if (!locked)
                    {
                        logger.LogWarning("CreateBet отклонён: лот {lotId} не найден", request.LotId);
                        return new BetResultDto
                        {
                            Status = BetResultStatus.NotFound,
                            Message = $"Лот с id {request.LotId} не найден."
                        };
                    }

                    LotDto? lot = await lotRepository.GetByIdAsync(request.LotId, innerCt);
                    if (lot is null)
                    {
                        logger.LogWarning("CreateBet отклонён: лот {lotId} не найден", request.LotId);
                        return new BetResultDto
                        {
                            Status = BetResultStatus.NotFound,
                            Message = $"Лот с id {request.LotId} не найден."
                        };
                    }

                    if (lot.SellerId == customerId)
                    {
                        logger.LogWarning(
                            "CreateBet отклонён: продавец {userId} пытается сделать ставку на свой лот {lotId}",
                            customerId, request.LotId);
                        return new BetResultDto
                        {
                            Status = BetResultStatus.InvalidData,
                            Message = "Продавец не может делать ставки на свой лот."
                        };
                    }

                    if (lot.ModerationStatus != ModerationStatus.Approved)
                    {
                        logger.LogWarning("CreateBet отклонён: лот {lotId} не одобрен модерацией", request.LotId);
                        return new BetResultDto
                        {
                            Status = BetResultStatus.InvalidData,
                            Message = "Ставки принимаются только по одобренным лотам."
                        };
                    }

                    if (lot.Status != LotStatus.Active)
                    {
                        logger.LogWarning("CreateBet отклонён: лот {lotId} не активен", request.LotId);
                        return new BetResultDto
                        {
                            Status = BetResultStatus.InvalidData,
                            Message = "Нельзя сделать ставку на не активный лот."
                        };
                    }

                    string? amountError = await ValidateAmountAsync(request.LotId, request.AmountRate, lot, innerCt);
                    if (amountError is not null)
                    {
                        logger.LogWarning(
                            "CreateBet отклонён: некорректная сумма от пользователя {userId}: {error}",
                            customerId, amountError);
                        return new BetResultDto
                        {
                            Status = BetResultStatus.InvalidData,
                            Message = amountError
                        };
                    }

                    BetDto bet = await betRepository.CreateBetAsync(request, customerId, innerCt);
                    logger.LogInformation(
                        "Ставка {betId} на лот {lotId} создана пользователем {userId}",
                        bet.Id, request.LotId, customerId);

                    return new BetResultDto
                    {
                        Status = BetResultStatus.Created,
                        Response = bet
                    };
                },
                static result => result.Status == BetResultStatus.Created,
                ct);
        }

        private async Task<string?> ValidateAmountAsync(
            long lotId,
            decimal amountRate,
            LotDto lot,
            CancellationToken ct)
        {
            decimal? maxBet = await betRepository.GetMaxAmountByLotIdAsync(lotId, ct);

            decimal minRequired = maxBet is null
                ? lot.StartPrice.GetValueOrDefault()
                : maxBet.GetValueOrDefault() + lot.MinStep.GetValueOrDefault();

            if (amountRate < minRequired)
            {
                return $"Ставка должна быть не меньше {minRequired}.";
            }

            return null;
        }

        private static BetResultDto NotFound(long id) => new()
        {
            Status = BetResultStatus.NotFound,
            Message = $"Ставка с id {id} не найдена."
        };
    }
}
