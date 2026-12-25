namespace OtusWebAuction.BL.Lots.Dto
{
    public sealed class LotShowcaseDto
    {
        /// <summary>Уникальный идентификатор</summary>
        public required long Id { get; init; }

        /// <summary>Наименование лота</summary>
        public string? Name { get; init; }

        /// <summary>Подробное описание лота</summary>
        public string? Description { get; init; }

        /// <summary>
        /// последняя ставка
        /// </summary>
        public decimal? CurrentBet { get; init; }

        /// <summary>
        /// Имя продавца
        /// </summary>
        public required string SellerName { get; init; }

        /// <summary>
        /// Обложка лота
        /// </summary>
        public LotImageDto? Image { get; init; }
    }
}
