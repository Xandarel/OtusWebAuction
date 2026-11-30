using Microsoft.Extensions.Options;
using OtusWebAuction.BL.Lots;
using OtusWebAuction.Options;

namespace OtusWebAuction.Background
{
    public sealed class LotExpirationBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptions<LotExpirationOptions> options,
        ILogger<LotExpirationBackgroundService> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            int seconds = options.Value.PollIntervalSeconds;
            if (seconds < 1)
            {
                seconds = 15;
            }

            logger.LogInformation("Сервис завершения торгов запущен, интервал {seconds} с", seconds);
            using PeriodicTimer timer = new(TimeSpan.FromSeconds(seconds));

            do
            {
                await FinishExpiredLotsAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        private async Task FinishExpiredLotsAsync(CancellationToken ct)
        {
            try
            {
                await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                LotExpirationHandler handler = scope.ServiceProvider.GetRequiredService<LotExpirationHandler>();
                await handler.FinishExpiredLots(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Не удалось закрыть лоты с истёкшим сроком торгов");
            }
        }
    }
}