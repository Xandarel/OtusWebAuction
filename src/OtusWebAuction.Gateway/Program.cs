using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using OtusWebAuction.Gateway.Options;

namespace OtusWebAuction.Gateway
{
    public class Program
    {
        public async static Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Configuration
                .SetBasePath(builder.Environment.ContentRootPath)
                .AddOcelot();

            string[] allowedOrigins = builder.Configuration
                .GetSection(CorsSettings.SectionName)
                .GetSection(nameof(CorsSettings.AllowedOrigins))
                .Get<string[]>()?
                .Where(origin => !string.IsNullOrWhiteSpace(origin))
                .ToArray() ?? [];

            builder.Services.AddCors(options =>
            {
                options.AddPolicy(CorsSettings.PolicyName, policy =>
                {
                    policy.WithOrigins(allowedOrigins)
                        .AllowAnyHeader()
                        .AllowCredentials()
                        .AllowAnyMethod();
                });
            });

            builder.Services.AddOcelot(builder.Configuration);

            builder.Services.AddControllers();
            builder.Services.AddOpenApi();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();
            app.UseCors(CorsSettings.PolicyName);
            app.UseAuthorization();
            app.MapControllers();

            await app.UseOcelot();
            await app.RunAsync();
        }
    }
}
