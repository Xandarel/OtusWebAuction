using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OtusWebAuction.DB.Models
{
    public sealed class LotImage
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }
        public long LotId { get; set; }
        public required string ObjectKey { get; set; }
        public required string ContentType { get; set; }
        public bool IsCover { get; set; }
        public int SortOrder { get; set; }
        public DateTime CreatedDate { get; set; }
        public Lot Lot { get; set; } = null!;
    }
}
