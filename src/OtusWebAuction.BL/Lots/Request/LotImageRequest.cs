namespace OtusWebAuction.BL.Lots.Request
{
    /// <summary>
    /// Данные изображения лота, полученные от клиента.
    /// </summary>
    public sealed class LotImageRequest
    {
        /// <summary>
        /// Содержимое файла
        /// </summary>
        public required Stream Content { get; init; }

        /// <summary>
        /// Исходное имя файла
        /// </summary>
        public required string FileName { get; init; }

        /// <summary>
        /// MIME-тип файла
        /// </summary>
        public required string ContentType { get; init; }

        /// <summary>
        /// Размер файла в байтах
        /// </summary>
        public long Length { get; init; }
    }
}
