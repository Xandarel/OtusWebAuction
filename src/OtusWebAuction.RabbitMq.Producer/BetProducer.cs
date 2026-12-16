using Microsoft.Extensions.Logging;
using OtusWebAuction.Domain.Bets;

namespace OtusWebAuction.RabbitMq.Producer
{
    public sealed class BetProducer(ILogger<BetProducer> logger)
    {
        public async Task SendBetToQueueAsync(CreateBetRequest request, Guid customerId, CancellationToken ct) => throw new NotImplementedException();
    }
}
