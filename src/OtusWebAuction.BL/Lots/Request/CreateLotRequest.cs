using OtusWebAuction.BL.Lots.Dto;

namespace OtusWebAuction.BL.Lots.Request
{
    /// <summary>
    /// Запрос для создания лота
    /// </summary>
    public sealed record CreateLotRequest
    {
        /// <summary>Наименование лота</summary>
        public string? Name { get; set; }

        /// <summary>Описание лота</summary>
        public string? Description { get; set; }

        /// <summary>Категория лота</summary>
        public int? CategoryId { get; set; }

        /// <summary>Стартовая цена лота</summary>
        public decimal? StartPrice { get; set; }

        /// <summary>Цена немедленного выкупа</summary>
        public decimal? BuyoutPrice { get; set; }

        /// <summary>Минимальное повышение ставки</summary>
        public decimal? MinStep { get; set; }

        /// <summary>
        /// Дата окончания торгов
        /// </summary>
        public DateTime? EndAt { get; set; }

        /// <summary>
        /// Изображения лота
        /// </summary>
        public List<LotImageDto>? Images { get; set; }
    }
}
