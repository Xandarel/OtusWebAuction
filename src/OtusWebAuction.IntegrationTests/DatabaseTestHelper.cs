namespace OtusWebAuction.IntegrationTests
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using OtusWebAuction.DB.Context;
    using OtusWebAuction.DB.Models;

    public static class DatabaseTestHelper
    {
        public static async Task<int> EnsureTestCategoryAsync(AuctionWebApplicationFactory factory)
        {
            using IServiceScope scope = factory.Services.CreateScope();
            AuctionDbContext dbContext = scope.ServiceProvider.GetRequiredService<AuctionDbContext>();

            Category? existingCategory = await dbContext.Categories
                .FirstOrDefaultAsync(x => x.IsActive);
            if (existingCategory is not null)
            {
                return existingCategory.Id;
            }

            Category category = new Category
            {
                Name = "Test category",
                IsActive = true
            };
            dbContext.Categories.Add(category);
            await dbContext.SaveChangesAsync();

            return category.Id;
        }
    }
}
