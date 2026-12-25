namespace OtusWebAuction.IntegrationTests
{
    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.AspNetCore.TestHost;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.DependencyInjection.Extensions;
    using Npgsql;
    using OtusWebAuction.BL.Interfaces.S3;
    using OtusWebAuction.IntegrationTests.Infrastructure;
    using OtusWebAuction.RabbitMq.Consumer;

    public class AuctionWebApplicationFactory : WebApplicationFactory<Program>
    {
        public string? ConnectionString { get; set; }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((context, configurationBuilder) =>
            {
                Dictionary<string, string?> testConfiguration = new Dictionary<string, string?>
                {
                    ["Postgres:Host"] = "localhost",
                    ["Postgres:Port"] = "5434",
                    ["Postgres:Database"] = "auction_test",
                    ["Postgres:Username"] = "postgres",
                    ["Postgres:Password"] = "postgres",
                    ["LotExpiration:PollIntervalSeconds"] = "3600",
                    ["Jwt:Issuer"] = "WebAuthAuctionBackend",
                    ["Jwt:Audience"] = "WebAuthAuctionClient",
                    ["Jwt:Key"] = "mysupersecret_secretsecretsecretkey!123",
                    ["RabbitMQOption:Host"] = "localhost",
                    ["RabbitMQOption:Port"] = "5672",
                    ["RabbitMQOption:BetOptions:ExchangeName"] = "bet",
                    ["RabbitMQOption:BetOptions:KeyTemplate"] = "bet.place.{0}",
                    ["RabbitMQOption:BetOptions:QueueName"] = "place-bet",
                    ["RabbitMQOption:UserEventsOptions:ExchangeName"] = "user.events",
                    ["RabbitMQOption:UserEventsOptions:RoutingKey"] = "user.registered",
                    ["RabbitMQOption:UserEventsOptions:QueueName"] = "auction.user-registered",
                    ["S3:ServiceUrl"] = "http://localhost:3900",
                    ["S3:Region"] = "garage",
                    ["S3:ForcePathStyle"] = "true",
                    ["S3:Bucket"] = "lot-images",
                    ["S3:AccessKey"] = "GKTESTACCESSKEY",
                    ["S3:SecretKey"] = "test-secret-key"
                };

                if (!string.IsNullOrWhiteSpace(ConnectionString))
                {
                    NpgsqlConnectionStringBuilder connectionStringBuilder = new NpgsqlConnectionStringBuilder(ConnectionString);
                    testConfiguration["Postgres:Host"] = connectionStringBuilder.Host;
                    testConfiguration["Postgres:Port"] = connectionStringBuilder.Port.ToString();
                    testConfiguration["Postgres:Database"] = connectionStringBuilder.Database;
                    testConfiguration["Postgres:Username"] = connectionStringBuilder.Username;
                    testConfiguration["Postgres:Password"] = connectionStringBuilder.Password;
                }

                configurationBuilder.AddInMemoryCollection(testConfiguration);
                configurationBuilder.AddEnvironmentVariables();
            });

            // Консьюмер при старте подключается к RabbitMQ. В тестах брокера нет,
            // необработанное исключение останавливает хост и гасит TestServer.
            builder.ConfigureTestServices(services =>
            {
                RemoveHostedService<BetConsumer>(services);
                RemoveHostedService<UserRegisteredConsumer>(services);
                services.RemoveAll<IObjectStorage>();
                services.AddSingleton<IObjectStorage, InMemoryObjectStorage>();
            });
        }

        private static void RemoveHostedService<T>(IServiceCollection services)
            where T : class
        {
            services.RemoveAll<T>();
            ServiceDescriptor? hosted = services.SingleOrDefault(
                descriptor => descriptor.ImplementationType == typeof(T));
            if (hosted is not null)
            {
                services.Remove(hosted);
            }
        }
    }
}
