namespace OtusWebAuction.Contracts.Options.RabbitMQ
{
    public sealed class BetOptions
    {
        public const string SectionName = "BetOptions";
        public required string ExchangeName { get; init; }
        public required string KeyTemplate { get; init; }

        public required string QueueName { get; init; }
    }
}
