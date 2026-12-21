using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using OtusWebAuction.Contracts.Options;
using OtusWebAuction.Gateway.Options;

namespace OtusWebAuction.Gateway
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Configuration
                .SetBasePath(builder.Environment.ContentRootPath)
                .AddOcelot();
            builder.Host.ConfigureServices((context, services) =>
            {
                string[] allowedOrigins = builder.Configuration
                    .GetSection(CorsSettings.SectionName)
                    .GetSection(nameof(CorsSettings.AllowedOrigins))
                    .Get<string[]>()?
                    .Where(origin => !string.IsNullOrWhiteSpace(origin))
                    .ToArray() ?? [];
                services.AddCors(options =>
                {
                    options.AddPolicy(CorsSettings.PolicyName, policy =>
                    {
                        policy.WithOrigins(allowedOrigins)
                            .AllowAnyHeader()
                            .AllowCredentials()
                            .AllowAnyMethod();
                    });
                });
                services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName);

                JwtOptions jwt = context.Configuration
                    .GetSection(JwtOptions.SectionName)
                    .Get<JwtOptions>()
                    ?? throw new InvalidOperationException("Section 'Jwt' is missing.");
                services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                    .AddJwtBearer(options =>
                    {
                        options.MapInboundClaims = false;
                        options.TokenValidationParameters = new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidIssuer = jwt.Issuer,
                            ValidateAudience = true,
                            ValidAudience = jwt.Audience,
                            ValidateLifetime = true,
                            IssuerSigningKey = jwt.GetSymmetricSecurityKey(),
                            ValidateIssuerSigningKey = true,
                            RoleClaimType = "Role"
                        };
                        options.Events = new JwtBearerEvents
                        {
                            OnAuthenticationFailed = authContext =>
                            {
                                var logger = authContext.HttpContext.RequestServices
                                    .GetRequiredService<ILoggerFactory>()
                                    .CreateLogger("JwtBearer");
                                logger.LogWarning(authContext.Exception, "JWT отклонён для {Path}", authContext.Request.Path);
                                return Task.CompletedTask;
                            },
                            OnMessageReceived = authContext =>
                            {
                                if (authContext.Request.Cookies.TryGetValue("access_token", out string? token))
                                {
                                    authContext.Token = token;
                                }

                                return Task.CompletedTask;
                            }
                        };
                    });
                services.AddOcelot(builder.Configuration);
                services.AddOpenApi();
            });

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();
            app.UseCors(CorsSettings.PolicyName);
            app.UseAuthorization();

            await app.UseOcelot();
            await app.RunAsync();
        }
    }
}
