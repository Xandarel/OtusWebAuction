using OtusWebAuction.Domain.Enums;

namespace OtusWebAuction.DB.Models
{
    public sealed class LotStateHistory
    {
        public int Id { get; set; }
        public long LotId { get; set; }
        public Lot Lot { get; set; } = null!;

        public LotStatus FromStatus { get; set; }
        public LotStatus ToStatus { get; set; }
        public DateTime ChangedAt { get; set; }

        public string? Comment { get; set; }
    }
}
