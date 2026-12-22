using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OtusWebAuction.BL.Bets.Dto;
using OtusWebAuction.BL.Interfaces.Bet;
using OtusWebAuction.BL.Interfaces.User;
using OtusWebAuction.Domain.RabbitMQ;
using OtusWebAuction.Contracts.Options.RabbitMQ;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OtusWebAuction.RabbitMq.Consumer
{
    public sealed class BetConsumer(ILogger<BetConsumer> logger,
        IOptions<RabbitMQOption> options,
        IServiceScopeFactory scopeFactory) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            RabbitMQOption rabbit = options.Value;
            BetOptions betOptions = rabbit.BetOptions
                ?? throw new InvalidOperationException("Section 'RabbitMQOption:BetOptions' is missing.");

            ConnectionFactory factory = new ConnectionFactory
            {
                HostName = rabbit.Host,
                Port = rabbit.Port,
                UserName = rabbit.UserName ?? ConnectionFactory.DefaultUser,
                Password = rabbit.Password ?? ConnectionFactory.DefaultPass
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
                    await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                    IUserRepository userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
                    await userRepository.EnsureExistsAsync(message.CustomerId, ct);
                    IBetRepository betRepository = scope.ServiceProvider.GetRequiredService<IBetRepository>();
                    BetDto bet = await betRepository.CreateBetAsync(message.ToBetRequest(), message.CustomerId, ct);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Не удалось обработать ставку, сообщение возвращено в очередь");
                    await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
                }
            };

            await channel.BasicConsumeAsync(
                queue: betOptions.QueueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: ct);

            await Task.Delay(Timeout.Infinite, ct);
        }
    }
}
