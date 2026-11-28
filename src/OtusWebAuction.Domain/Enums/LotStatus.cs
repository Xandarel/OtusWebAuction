namespace OtusWebAuction.Domain.Enums
{
    // Статус лота
    public enum LotStatus
    {
        /// <summary>
        /// Черновик
        /// </summary>
        Draft = 0,
        /// <summary>
        /// Опубликован
        /// </summary>
        Published = 1,

        /// <summary>
        /// Удален
        /// </summary>
        Deleted = 2,

        /// <summary>
        /// Удален
        /// </summary>
        Archived = 3,

        /// <summary>
        /// Завершёны торги, лот закрыт
        /// </summary>  
        Finished = 4,

        /// <summary>
        /// Отменён
        /// </summary>
        Cancelled = 5,

        /// <summary>
        /// Оплечен покупателем
        /// </summary>
        Paid = 6,

        /// <summary>
        /// Отправлен продавцом
        /// </summary>
        Sended = 7,

        /// <summary>
        /// Получен покупателем
        /// </summary>
        Delivered = 8,
        /// <summary>
        /// Завершен
        /// </summary>
        Closed = 9,

        /// <summary>
        /// Активный
        /// </summary>
        Active = 10,
    }
}
