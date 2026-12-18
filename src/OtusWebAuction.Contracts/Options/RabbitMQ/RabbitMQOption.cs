namespace OtusWebAuction.Contracts.Options.RabbitMQ
{
    public sealed class RabbitMQOption
    {
        public const string SectionName = "RabbitMQOption";
        public required int Port { get; init; }
        public required string Host { get; init; }
        public required BetOptions BetOptions { get; init; }
        public required UserEventsOptions UserEventsOptions { get; init; }
    }
}
