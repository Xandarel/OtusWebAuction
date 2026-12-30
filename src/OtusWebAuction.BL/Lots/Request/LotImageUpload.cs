namespace OtusWebAuction.BL.Lots.Request
{
    /// <summary>
    /// Файл изображения, полученный от клиента.
    /// </summary>
    public sealed class LotImageUpload
    {
        /// <summary>Содержимое файла</summary>
        public required Stream Content { get; init; }

        /// <summary>MIME-тип файла</summary>
        public required string ContentType { get; init; }

        /// <summary>Размер файла в байтах</summary>
        public long Length { get; init; }
    }
}
