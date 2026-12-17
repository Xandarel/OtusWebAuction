using OtusWebAuction.Domain.Bets;

namespace OtusWebAuction.Domain.RabbitMQ
{
    public sealed class Message
    {
        public required long LotId { get; set; }
        public required decimal AmountRate { get; set; }
        public required Guid CustomerId { get; set; }

        public CreateBetRequest ToBetRequest() => new()
        {
            LotId = LotId,
            AmountRate = AmountRate
        };
    }
}
