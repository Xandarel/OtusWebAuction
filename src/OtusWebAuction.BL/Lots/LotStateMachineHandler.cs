using Microsoft.Extensions.Logging;
using OtusWebAuction.BL.Interfaces.Lot;
using OtusWebAuction.Domain.Enums;
using OtusWebAuction.Domain.Lots.State;

namespace OtusWebAuction.BL.Lots
{
    public sealed class LotStateMachineHandler(ILotRepository lotRepository, ILogger<LotStateMachineHandler> logger)
    {
        /// <summary>
        /// Вход в автомат: новый лот появляется черновиком.
        /// </summary>
        public LotStatus InitialStatus => DraftLotState.Instance.Status;

        public Task<LotStatus?> Publish(long lotId, CancellationToken ct) =>
            Apply(lotId, static state => state.Publish(), ct);

        public Task<LotStatus?> Cancel(long lotId, CancellationToken ct) =>
            Apply(lotId, static state => state.Cancel(), ct);

        public Task<LotStatus?> Archive(long lotId, CancellationToken ct) =>
            Apply(lotId, static state => state.Archive(), ct);

        public Task<LotStatus?> Delete(long lotId, CancellationToken ct) =>
            Apply(lotId, static state => state.Delete(), ct);

        public Task<LotStatus?> Finish(long lotId, CancellationToken ct) =>
            Apply(lotId, static state => state.Finish(), ct);

        public Task<LotStatus?> Pay(long lotId, CancellationToken ct) =>
            Apply(lotId, static state => state.Pay(), ct);

        public Task<LotStatus?> MarkSent(long lotId, CancellationToken ct) =>
            Apply(lotId, static state => state.MarkSent(), ct);

        public Task<LotStatus?> MarkDelivered(long lotId, CancellationToken ct) =>
            Apply(lotId, static state => state.MarkDelivered(), ct);

        public Task<LotStatus?> Close(long lotId, CancellationToken ct) =>
            Apply(lotId, static state => state.Close(), ct);

        private async Task<LotStatus?> Apply(
            long lotId,
            Func<ILotState, TransitionResult> transition,
            CancellationToken ct)
        {
            try
            {
                LotStatus? current = await lotRepository.GetLotStatusById(lotId, ct);
                if (current is null)
                {
                    logger.LogWarning("Лот с идентификатором {LotId} не найден", lotId);

                    return null;
                }

                TransitionResult result = transition(LotStates.From(current.Value));
                if (!result.Allowed)
                {
                    logger.LogWarning(
                        "Невозможно изменить состояние лота {LotId} из {CurrentState}",
                        lotId,
                        current);

                    return current;
                }

                int updated = await lotRepository.ChangeLotStatusFrom(lotId, current.Value, result.Status, ct);
                if (updated == 0)
                {
                    logger.LogInformation(
                        "Лот {LotId} не переведён в {Status}: статус уже изменился",
                        lotId,
                        result.Status);
                    return current;
                }

                return result.Status;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка при изменении состояния лота {LotId}", lotId);

                return null;
            }
        }
    }
}
