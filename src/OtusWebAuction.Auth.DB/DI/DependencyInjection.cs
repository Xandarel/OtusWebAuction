using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OtusWebAuction.Auth.DB.Context;

namespace OtusWebAuction.Auth.DB.DI
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddAuthDatabase(this IServiceCollection services, string connectionString)
        {
            services.AddDbContext<AuthDbContext>(options =>
                options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure()));

            return services;
        }
    }
}
