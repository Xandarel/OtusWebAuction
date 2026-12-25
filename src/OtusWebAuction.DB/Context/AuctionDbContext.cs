using Microsoft.EntityFrameworkCore;
using OtusWebAuction.DB.Models;

namespace OtusWebAuction.DB.Context
{
    public sealed class AuctionDbContext : DbContext
    {
        /// <summary>
        /// Идентификаторы пользователей (для FK лотов и ставок).
        /// </summary>
        public DbSet<User> Users { get; set; }

        /// <summary>
        /// Категории товаров
        /// </summary>
        public DbSet<Category> Categories { get; set; }

        /// <summary>
        /// Лоты аукциона
        /// </summary>
        public DbSet<Lot> Lots { get; set; }

        /// <summary>
        /// Ставки на лоты аукциона
        /// </summary>
        public DbSet<Bet> Bets { get; set; }

        /// <summary>
        /// Изображения лота
        /// </summary>
        public DbSet<LotImage> LotImages { get; set; }

        public AuctionDbContext(DbContextOptions<AuctionDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuctionDbContext).Assembly);
    }
}
