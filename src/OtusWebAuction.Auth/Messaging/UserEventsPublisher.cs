using System.Text.Json;
using Microsoft.Extensions.Options;
using OtusWebAuction.Auth.BL.Interfaces;
using OtusWebAuction.Contracts.Events;
using OtusWebAuction.Contracts.Options.RabbitMQ;
using RabbitMQ.Client;

namespace OtusWebAuction.Auth.Messaging
{
    public sealed class UserEventsPublisher(
        ILogger<UserEventsPublisher> logger,
        IOptions<RabbitMQOption> options) : IUserEventsPublisher
    {
        public async Task PublishUserRegisteredAsync(Guid userId, DateTime createdAt, CancellationToken ct)
        {
            RabbitMQOption rabbit = options.Value;
            UserEventsOptions userEvents = rabbit.UserEventsOptions
                ?? throw new InvalidOperationException("Section 'RabbitMQOption:UserEventsOptions' is missing.");

            byte[] body = JsonSerializer.SerializeToUtf8Bytes(new UserRegisteredEvent(userId, createdAt));

            var factory = new ConnectionFactory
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

            await channel.BasicPublishAsync(
                exchange: userEvents.ExchangeName,
                routingKey: userEvents.RoutingKey,
                mandatory: true,
                basicProperties: new BasicProperties
                {
                    Persistent = true,
                    ContentType = "application/json"
                },
                body: body,
                cancellationToken: ct);

            logger.LogInformation(
                "UserRegistered для {UserId} отправлен в обмен {Exchange} с ключом {RoutingKey}",
                userId,
                userEvents.ExchangeName,
                userEvents.RoutingKey);
        }
    }
}
