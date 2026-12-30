using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OtusWebAuction.DB.Models;

namespace OtusWebAuction.DB.Configurations
{
    public sealed class LotImageConfiguration : IEntityTypeConfiguration<LotImage>
    {
        public void Configure(EntityTypeBuilder<LotImage> builder)
        {
            builder.ToTable("LotImages");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.LotId).IsRequired();
            builder.Property(x => x.ObjectKey)
                .HasMaxLength(512)
                .IsRequired();
            builder.Property(x => x.ContentType)
                .HasMaxLength(128)
                .IsRequired();
            builder.Property(x => x.IsCover).IsRequired();
            builder.Property(x => x.SortOrder).IsRequired();
            builder.Property(x => x.CreatedDate).IsRequired();
            builder.HasOne(x => x.Lot)
                .WithMany(x => x.Images)
                .HasForeignKey(x => x.LotId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasIndex(x => x.LotId)
                .HasDatabaseName("IX_LotImages_LotId");
            builder.HasIndex(x => x.LotId)
                .IsUnique()
                .HasFilter("\"IsCover\" = TRUE")
                .HasDatabaseName("IX_LotImages_LotId_Cover");
        }
    }
}
