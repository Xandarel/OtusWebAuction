using Microsoft.Extensions.Logging;
using OtusWebAuction.BL.Interfaces.Lot;
using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.BL.Lots
{
    public sealed class LotExpirationHandler(
        ILotRepository lotRepository,
        LotStateMachineHandler stateMachine,
        ILogger<LotExpirationHandler> logger)
    {
        public async Task FinishExpiredLots(CancellationToken ct)
        {
            IEnumerable<long> lotIds = await lotRepository.GetLotIdsByStatus(LotStatus.Active, DateTime.UtcNow, ct);
            foreach (long lotId in lotIds)
            {
                try
                {
                    LotStatus? next = await stateMachine.ChangeLotState(lotId, LotStatus.Finished, ct);
                    if (next != LotStatus.Finished)
                    {
                        continue;
                    }

                    int updated = await lotRepository.ChangeLotStatusFrom(lotId, LotStatus.Active, LotStatus.Finished, ct);
                    if (updated == 0)
                    {
                        logger.LogInformation(
                            "Лот {lotId} не переведён в {status}: статус уже изменился",
                            lotId,
                            LotStatus.Finished);
                        continue;
                    }

                    logger.LogInformation("Лот {lotId} переведён в {status}: срок торгов истёк", lotId, LotStatus.Finished);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Не удалось завершить торги по лоту {lotId}", lotId);
                }
            }
        }
    }
}