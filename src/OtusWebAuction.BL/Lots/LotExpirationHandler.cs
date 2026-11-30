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

                    await lotRepository.ChangeLotStatus(lotId, LotStatus.Finished, ct);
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