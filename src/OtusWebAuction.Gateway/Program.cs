
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

namespace OtusWebAuction.Gateway
{
    public class Program
    {
        public async static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Configuration
            .SetBasePath(builder.Environment.ContentRootPath)
            .AddOcelot(); // single ocelot.json file in read-only mode

            builder.Services
            .AddOcelot(builder.Configuration);

            builder.Services.AddControllers();
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();

            app.MapControllers();

            await app.UseOcelot();
            await app.RunAsync();
        }
    }
}
