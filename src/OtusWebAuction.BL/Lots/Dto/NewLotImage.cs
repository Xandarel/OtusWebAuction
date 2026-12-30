namespace OtusWebAuction.BL.Lots.Dto
{
    /// <summary>
    /// Изображение, которое нужно сохранить в базе после загрузки в хранилище.
    /// </summary>
    public sealed class NewLotImage
    {
        public required string ObjectKey { get; init; }

        public required string ContentType { get; init; }

        public bool IsCover { get; init; }
    }
}
