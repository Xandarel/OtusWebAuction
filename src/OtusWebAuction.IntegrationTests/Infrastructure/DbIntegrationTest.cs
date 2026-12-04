namespace OtusWebAuction.IntegrationTests.Infrastructure
{
    using Microsoft.AspNetCore.Mvc.Testing;
    using Npgsql;

    [Collection(PostgresCollection.Name)]
    public abstract class DbIntegrationTest : IAsyncLifetime
    {
        private TestDatabase? _testDatabase;

        protected DbIntegrationTest(PostgresContainerFixture postgresContainerFixture)
        {
            PostgresContainerFixture = postgresContainerFixture;
        }

        protected PostgresContainerFixture PostgresContainerFixture { get; }

        protected AuctionWebApplicationFactory Factory { get; private set; } = null!;

        protected HttpClient Client { get; private set; } = null!;

        public async Task InitializeAsync()
        {
            string databaseName = $"auction_test_{Guid.NewGuid():N}";
            _testDatabase = new TestDatabase(PostgresContainerFixture, databaseName);
            await _testDatabase.CreateAsync();

            // CreateBuilder читает переменные окружения раньше конфигурации фабрики,
            // и user secrets иначе подменяют базу контейнера.
            ApplyPostgresEnvironment(_testDatabase.ConnectionString);

            Factory = new AuctionWebApplicationFactory
            {
                ConnectionString = _testDatabase.ConnectionString
            };
            Client = Factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                HandleCookies = true,
            });
            Client.DefaultRequestHeaders.Add("X-Requested-With", "fetch");
        }

        public async Task DisposeAsync()
        {
            Client.Dispose();
            await Factory.DisposeAsync();
            ClearPostgresEnvironment();

            if (_testDatabase is not null)
            {
                await _testDatabase.DropAsync();
            }
        }

        private static void ApplyPostgresEnvironment(string connectionString)
        {
            NpgsqlConnectionStringBuilder builder = new(connectionString);
            Environment.SetEnvironmentVariable("Postgres__Host", builder.Host);
            Environment.SetEnvironmentVariable("Postgres__Port", builder.Port.ToString());
            Environment.SetEnvironmentVariable("Postgres__Database", builder.Database);
            Environment.SetEnvironmentVariable("Postgres__Username", builder.Username);
            Environment.SetEnvironmentVariable("Postgres__Password", builder.Password);
            Environment.SetEnvironmentVariable("LotExpiration__PollIntervalSeconds", "3600");
        }

        private static void ClearPostgresEnvironment()
        {
            Environment.SetEnvironmentVariable("Postgres__Host", null);
            Environment.SetEnvironmentVariable("Postgres__Port", null);
            Environment.SetEnvironmentVariable("Postgres__Database", null);
            Environment.SetEnvironmentVariable("Postgres__Username", null);
            Environment.SetEnvironmentVariable("Postgres__Password", null);
            Environment.SetEnvironmentVariable("LotExpiration__PollIntervalSeconds", null);
        }
    }
}
