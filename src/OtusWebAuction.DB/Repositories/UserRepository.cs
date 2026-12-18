using Microsoft.EntityFrameworkCore;
using OtusWebAuction.BL.Interfaces.User;
using OtusWebAuction.DB.Context;
using OtusWebAuction.DB.Models;

namespace OtusWebAuction.DB.Repositories
{
    public sealed class UserRepository(AuctionDbContext dbContext) : IUserRepository
    {
        public async Task EnsureExistsAsync(Guid id, CancellationToken ct)
        {
            DateTime createdAt = DateTime.UtcNow;
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO "Users" ("Id", "CreatedDate")
                VALUES ({id}, {createdAt})
                ON CONFLICT ("Id") DO NOTHING
                """,
                ct);
        }
    }
}
