namespace OtusWebAuction.IntegrationTests
{
    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.AspNetCore.TestHost;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.DependencyInjection.Extensions;
    using Npgsql;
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
                    ["LotExpiration:PollIntervalSeconds"] = "3600"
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
                services.RemoveAll<BetConsumer>();
                ServiceDescriptor? hostedConsumer = services.SingleOrDefault(
                    descriptor => descriptor.ImplementationType == typeof(BetConsumer));
                if (hostedConsumer is not null)
                {
                    services.Remove(hostedConsumer);
                }
            });
        }
    }
}
