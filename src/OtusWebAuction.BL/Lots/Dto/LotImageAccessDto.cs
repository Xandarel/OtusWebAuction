using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.BL.Lots.Dto
{
    /// <summary>
    /// Данные изображения для проверки доступа и чтения файла.
    /// </summary>
    public sealed class LotImageAccessDto
    {
        public required string ObjectKey { get; init; }

        public required string ContentType { get; init; }

        public bool IsCover { get; init; }

        public required LotStatus LotStatus { get; init; }

        public ModerationStatus? ModerationStatus { get; init; }

        public required Guid SellerId { get; init; }
    }
}
