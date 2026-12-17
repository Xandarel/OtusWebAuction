using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OtusWebAuction.BL.Bets.Dto;
using OtusWebAuction.BL.Interfaces.Bet;
using OtusWebAuction.Domain.RabbitMQ;
using OtusWebAuction.Domain.RabbitMQ.Option;
using OtusWebAuction.RabbitMq.Producer;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OtusWebAuction.RabbitMq.Consumer
{
    public sealed class BetConsumer(ILogger<BetProducer> logger,
        IOptions<RabbitMQOption> options,
        IBetRepository betRepository) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            RabbitMQOption rabbit = options.Value;
            ConnectionFactory factory = new ConnectionFactory
            {
                HostName = rabbit.Host,
                Port = rabbit.Port
            };

            await using IConnection connection = await factory.CreateConnectionAsync(ct);
            await using IChannel channel = await connection.CreateChannelAsync(cancellationToken: ct);

            // Следующее сообщение придёт только после ack предыдущего.
            await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: ct);

            AsyncEventingBasicConsumer consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (_, delivery) =>
            {
                try
                {
                    Message? message = JsonSerializer.Deserialize<Message>(delivery.Body.Span);
                    if (message is null)
                    {
                        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);

                        return;
                    }

                    logger.LogInformation(
                        "Получена ставка {AmountRate} на лот {LotId} от {CustomerId}",
                        message.AmountRate,
                        message.LotId,
                        message.CustomerId);

                    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
                    BetDto bet = await betRepository.CreateBetAsync(message.ToBetRequest(), message.CustomerId, ct);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Не удалось обработать ставку, сообщение возвращено в очередь");
                    await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
                }
            };

            await channel.BasicConsumeAsync(
                queue: rabbit.BetOptions.QueueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: ct);

            await Task.Delay(Timeout.Infinite, ct);
        }
    }
}
