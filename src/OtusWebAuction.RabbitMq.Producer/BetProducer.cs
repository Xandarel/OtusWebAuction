using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OtusWebAuction.Domain.Bets;
using OtusWebAuction.Domain.RabbitMQ;
using OtusWebAuction.Contracts.Options.RabbitMQ;
using RabbitMQ.Client;

namespace OtusWebAuction.RabbitMq.Producer
{
    public sealed class BetProducer(ILogger<BetProducer> logger, IOptions<RabbitMQOption> options)
    {
        public async Task SendBetToQueueAsync(CreateBetRequest request, Guid customerId, CancellationToken ct)
        {
            RabbitMQOption rabbit = options.Value;
            BetOptions bet = rabbit.BetOptions
                ?? throw new InvalidOperationException("Section 'RabbitMQOption:BetOptions' is missing.");
            string routingKey = string.Format(System.Globalization.CultureInfo.InvariantCulture, bet.KeyTemplate, request.LotId);

            byte[] body = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new Message
            {
                LotId = request.LotId,
                AmountRate = request.AmountRate,
                CustomerId = customerId
            });

            var factory = new ConnectionFactory
            {
                HostName = rabbit.Host,
                Port = rabbit.Port,
                UserName = rabbit.UserName ?? ConnectionFactory.DefaultUser,
                Password = rabbit.Password ?? ConnectionFactory.DefaultPass
            };

            await using IConnection connection = await factory.CreateConnectionAsync(ct);
            await using IChannel channel = await connection.CreateChannelAsync(cancellationToken: ct);

            await channel.BasicPublishAsync(
                exchange: bet.ExchangeName,
                routingKey: routingKey,
                mandatory: true,
                basicProperties: new BasicProperties
                {
                    Persistent = true,
                    ContentType = "application/json"
                },
                body: body,
                cancellationToken: ct);

            logger.LogInformation(
                "Ставка на лот {LotId} отправлена в обмен {Exchange} с ключом {RoutingKey}",
                request.LotId,
                bet.ExchangeName,
                routingKey);
        }
    }
}
