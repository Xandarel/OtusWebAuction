namespace OtusWebAuction.Contracts.Options.RabbitMQ
{
    public sealed class UserEventsOptions
    {
        public const string SectionName = "UserEvents";
        public required string ExchangeName { get; init; }
        public required string RoutingKey { get; init; }

        public required string QueueName { get; init; }
    }
}
