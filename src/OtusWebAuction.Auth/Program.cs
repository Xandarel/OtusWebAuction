
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using OtusWebAuction.Auth.BL.Interfaces;
using OtusWebAuction.Auth.BL.Users;
using OtusWebAuction.Auth.DB.DI;
using OtusWebAuction.Auth.DB.Options;
using OtusWebAuction.Auth.DB.Repositories;
using OtusWebAuction.Auth.Messaging;
using OtusWebAuction.Auth.Security;
using OtusWebAuction.Contracts.Options;
using Serilog;

namespace OtusWebAuction.Auth
{
    public class Program
    {
        public static void Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            builder.Host.UseSerilog((context, _, configuration) => configuration
                .ReadFrom.Configuration(context.Configuration)
                .Enrich.FromLogContext());
            builder.Host.ConfigureServices((context, services) =>
            {
                services.AddControllers().AddJsonOptions(options =>
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
                services.AddOpenApi();
                services.AddEndpointsApiExplorer();
                services.AddSwaggerGen(options =>
                {
                    options.SwaggerDoc("v1", new OpenApiInfo
                    {
                        Title = "Order Service API",
                        Version = "v1",
                        Description = "A REST API with Swagger for the Indotalent order service.",

                    });

                    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.Http,
                        Scheme = "bearer",
                        BearerFormat = "JWT",
                        In = ParameterLocation.Header,
                        Name = "Authorization",
                        Description = "JWT из Login или RegisterUser"
                    });

                    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                    });

                });

                services.AddTransient<IUserHandler, UserHandler>();
                services.AddTransient<IUserRepository, UserRepository>();
                services.AddTransient<IPasswordHasher, UserPasswordHasher>();
                services.AddTransient<IUserEventsPublisher, UserEventsPublisher>();
                services.AddTransient<JwtTokenFactory>();
                services.AddOptions<PostgresOptions>().BindConfiguration(PostgresOptions.SectionName);
                PostgresOptions postgres = context.Configuration
                    .GetSection(PostgresOptions.SectionName)
                    .Get<PostgresOptions>()
                    ?? throw new InvalidOperationException("Section 'Postgres' is missing.");
                services.AddAuthDatabase(postgres.BuildConnectionString());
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
            });

            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Auth Service v1");
            });

            app.Run();
        }
    }
}
