namespace OtusWebAuction.BL.Bets.Request
{
    public sealed record CreateBetRequest
    {
        /// <summary>Идентификатор лота</summary>
        public required long LotId { get; set; }

        /// <summary>Значение ставки</summary>
        public required decimal AmountRate { get; set; }
    }
}
