using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OtusWebAuction.BL.Interfaces.User;
using OtusWebAuction.Contracts.Events;
using OtusWebAuction.Contracts.Options.RabbitMQ;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OtusWebAuction.RabbitMq.Consumer
{
    public sealed class UserRegisteredConsumer(
        ILogger<UserRegisteredConsumer> logger,
        IOptions<RabbitMQOption> options,
        IServiceScopeFactory scopeFactory) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            RabbitMQOption rabbit = options.Value;
            UserEventsOptions userEvents = rabbit.UserEventsOptions
                ?? throw new InvalidOperationException("Section 'RabbitMQOption:UserEventsOptions' is missing.");

            ConnectionFactory factory = new ConnectionFactory
            {
                HostName = rabbit.Host,
                Port = rabbit.Port,
                UserName = rabbit.UserName ?? ConnectionFactory.DefaultUser,
                Password = rabbit.Password ?? ConnectionFactory.DefaultPass
            };

            await using IConnection connection = await factory.CreateConnectionAsync(ct);
            await using IChannel channel = await connection.CreateChannelAsync(cancellationToken: ct);

            await channel.ExchangeDeclareAsync(
                exchange: userEvents.ExchangeName,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                cancellationToken: ct);

            await channel.QueueDeclareAsync(
                queue: userEvents.QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: ct);

            await channel.QueueBindAsync(
                queue: userEvents.QueueName,
                exchange: userEvents.ExchangeName,
                routingKey: userEvents.RoutingKey,
                cancellationToken: ct);

            await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: ct);

            AsyncEventingBasicConsumer consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (_, delivery) =>
            {
                try
                {
                    UserRegisteredEvent? message = JsonSerializer.Deserialize<UserRegisteredEvent>(delivery.Body.Span);
                    if (message is null)
                    {
                        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                        return;
                    }

                    await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                    IUserRepository userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
                    await userRepository.EnsureExistsAsync(message.UserId, ct);

                    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
                    logger.LogInformation("Пользователь {UserId} синхронизирован в auction", message.UserId);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Не удалось обработать UserRegistered, сообщение возвращено в очередь");
                    await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
                }
            };

            await channel.BasicConsumeAsync(
                queue: userEvents.QueueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: ct);

            await Task.Delay(Timeout.Infinite, ct);
        }
    }
}
