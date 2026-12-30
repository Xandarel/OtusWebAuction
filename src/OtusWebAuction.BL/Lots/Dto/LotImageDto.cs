namespace OtusWebAuction.BL.Lots.Dto
{
    /// <summary>
    /// Изображение лота в ответе API.
    /// </summary>
    public sealed class LotImageDto
    {
        /// <summary>Идентификатор изображения</summary>
        public required long Id { get; init; }

        /// <summary>URL для получения файла через API</summary>
        public required string Url { get; init; }

        /// <summary>Признак обложки лота</summary>
        public bool IsCover { get; init; }

        /// <summary>Порядок отображения в галерее</summary>
        public int SortOrder { get; init; }
    }
}
