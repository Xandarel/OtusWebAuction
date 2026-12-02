using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OtusWebAuction.DB.Models;

namespace OtusWebAuction.DB.Configurations
{
    public sealed class LotStateHistoryConfiguration : IEntityTypeConfiguration<LotStateHistory>
    {
        public void Configure(EntityTypeBuilder<LotStateHistory> builder)
        {
            builder.ToTable("LotStateHistories");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.ChangedAt)
                .IsRequired();
            builder.Property(x => x.Comment)
                .HasMaxLength(256);
            builder.HasOne(x => x.Lot)
                .WithMany(x => x.LotStateHistories)
                .HasForeignKey(x => x.LotId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
