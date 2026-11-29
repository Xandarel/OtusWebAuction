using Microsoft.Extensions.Logging;
using OtusWebAuction.BL.Interfaces.Lot;
using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.BL.Lots
{
    public sealed class LotStateMachineHandler(ILotRepository lotRepository, ILogger<LotHandler> logger)
    {
        /// <summary>
        /// Вход в автомат: новый лот появляется черновиком.
        /// </summary>
        public LotStatus InitialStatus => LotStatus.Draft;

        private static readonly Dictionary<LotStatus, IReadOnlyCollection<LotStatus>> _allowedTransitions = new()
        {
            { LotStatus.Draft, new List<LotStatus> { LotStatus.Published, LotStatus.Cancelled, LotStatus.Archived, LotStatus.Deleted } },
            { LotStatus.Published, new List<LotStatus> { LotStatus.Active, LotStatus.Cancelled } },
            { LotStatus.Active, new List<LotStatus> { LotStatus.Finished, LotStatus.Cancelled } },
            { LotStatus.Finished, new List<LotStatus> { LotStatus.Paid} },
            {LotStatus.Paid, new List<LotStatus> { LotStatus.Sended } },
            {LotStatus.Sended, new List<LotStatus> { LotStatus.Delivered } },
            {LotStatus.Delivered, new List<LotStatus> { LotStatus.Closed } }
        };

        public async Task<bool> ChangeLotState(long lotId, LotStatus newStatus, CancellationToken ct)
        {
            try
            {
                LotStatus? oldStatus = await lotRepository.GetLotStatusById(lotId, ct);
                if (oldStatus is null)
                {
                    logger.LogWarning("Лот с идентификатором {LotId} не найден", lotId);
                    return false;
                }

                if (!_allowedTransitions.TryGetValue(oldStatus.Value, out var allowedStatuses) || !allowedStatuses.Contains(newStatus))
                {
                    logger.LogWarning("Невозможно изменить состояние лота {LotId} с {CurrentState} на {NewState}", lotId, oldStatus, newStatus);
                    return false;
                }

                await lotRepository.ChangeLotStatus(lotId, newStatus, ct);
                logger.LogInformation("Состояние лота {LotId} изменено c {OldState} на {NewState}", lotId, oldStatus, newStatus);
                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка при изменении состояния лота {LotId} на {NewState}", lotId, newStatus);
                return false;
            }
        }
    }
}
