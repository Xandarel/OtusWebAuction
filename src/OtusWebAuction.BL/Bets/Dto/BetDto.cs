namespace OtusWebAuction.BL.Bets.Dto
{
    public class BetDto
    {
        /// <summary>Уникальный идентификатор</summary>
        public required long Id { get; init; }

        /// <summary>Идентификатор лота</summary>
        public required long LotId { get; init; }

        /// <summary>Идентификатор покупателя</summary>
        public required Guid CustomerId { get; init; }

        /// <summary>Дата создания ставки</summary>
        public DateTime CreatedDate { get; init; }

        /// <summary>Значение ставки</summary>
        public decimal AmountRate { get; init; }
    }
}
