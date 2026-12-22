namespace OtusWebAuction.Contracts.Options.RabbitMQ
{
    public sealed class RabbitMQOption
    {
        public const string SectionName = "RabbitMQOption";
        public required int Port { get; init; }
        public required string Host { get; init; }
        public string? UserName { get; init; }
        public string? Password { get; init; }
        public BetOptions? BetOptions { get; init; }
        public UserEventsOptions? UserEventsOptions { get; init; }
    }
}
