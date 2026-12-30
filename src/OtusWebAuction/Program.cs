using System.Text.Json.Serialization;
using Amazon.Runtime;
using Amazon.S3;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using OtusWebAuction.Background;
using OtusWebAuction.BL.Bets;
using OtusWebAuction.BL.Catrgory;
using OtusWebAuction.BL.Interfaces.Bet;
using OtusWebAuction.BL.Interfaces.Categories;
using OtusWebAuction.BL.Interfaces.Lot;
using OtusWebAuction.BL.Interfaces.S3;
using OtusWebAuction.BL.Interfaces.User;
using OtusWebAuction.BL.Lots;
using OtusWebAuction.Contracts.Options;
using OtusWebAuction.Contracts.Options.RabbitMQ;
using OtusWebAuction.DB.DI;
using OtusWebAuction.DB.Options;
using OtusWebAuction.DB.Repositories;
using OtusWebAuction.Options;
using OtusWebAuction.RabbitMq.Consumer;
using OtusWebAuction.Security;
using OtusWebAuction.Storage;
using Serilog;
using Serilog.Events;

namespace OtusWebAuction
{
    public class Program
    {
        public static void Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            builder.Host.UseSerilog((context, _, configuration) => configuration
                .ReadFrom.Configuration(context.Configuration)
                .Enrich.FromLogContext());

            const long maxImageUploadBytes = 52_428_800;
            builder.WebHost.ConfigureKestrel(server =>
            {
                server.Limits.MaxRequestBodySize = maxImageUploadBytes;
            });

            builder.Host.ConfigureServices((context, services) =>
            {
                services.Configure<FormOptions>(options =>
                {
                    options.MultipartBodyLengthLimit = maxImageUploadBytes;
                });
                services.AddControllers().AddJsonOptions(options =>
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

                string[] allowedOrigins = context.Configuration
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
                services.AddOpenApi();
                services.AddEndpointsApiExplorer();
                services.AddSwaggerGen(options =>
                {
                    options.SwaggerDoc("v1", new OpenApiInfo
                    {
                        Title = "Auction Service API",
                        Version = "v1",
                        Description = "Лоты, ставки и категории аукциона."
                    });

                    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.Http,
                        Scheme = "bearer",
                        BearerFormat = "JWT",
                        In = ParameterLocation.Header,
                        Name = "Authorization",
                        Description = "JWT из Auth-сервиса (Login / RegisterUser)"
                    });

                    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                    });
                });

                JwtOptions jwt = context.Configuration
                    .GetSection(JwtOptions.SectionName)
                    .Get<JwtOptions>()
                    ?? throw new InvalidOperationException("Section 'Jwt' is missing.");
                services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName);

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

                services.AddTransient<IUserRepository, UserRepository>();
                services.AddTransient<ICategoryRepository, CategoryRepository>();
                services.AddTransient<ICategoryHandler, CategoryHandler>();
                services.AddTransient<ILotRepository, LotRepository>();
                services.AddTransient<LotStateMachineHandler>();
                services.AddTransient<ILotHandler, LotHandler>();
                services.AddTransient<IBetRepository, BetRepository>();
                services.AddTransient<IBetHandler, BetHandler>();
                services.AddOptions<PostgresOptions>().BindConfiguration(PostgresOptions.SectionName);
                PostgresOptions postgres = context.Configuration
                    .GetSection(PostgresOptions.SectionName)
                    .Get<PostgresOptions>()
                    ?? throw new InvalidOperationException("Section 'Postgres' is missing.");
                services.AddDatabase(postgres.BuildConnectionString());

                services.AddScoped<LotExpirationHandler>();
                services.AddHostedService<LotExpirationBackgroundService>();
                services.AddHostedService<BetConsumer>();
                services.AddHostedService<UserRegisteredConsumer>();
                services.AddOptions<LotExpirationOptions>().BindConfiguration(LotExpirationOptions.SectionName);
                services.AddOptions<RabbitMQOption>().BindConfiguration(RabbitMQOption.SectionName);
                services.AddOptions<S3Options>().BindConfiguration(S3Options.SectionName);
                S3Options s3 = context.Configuration
                    .GetSection(S3Options.SectionName)
                    .Get<S3Options>()
                    ?? throw new InvalidOperationException("Section 'S3' is missing.");
                if (string.IsNullOrWhiteSpace(s3.ServiceUrl)
                    || string.IsNullOrWhiteSpace(s3.Region)
                    || string.IsNullOrWhiteSpace(s3.Bucket)
                    || string.IsNullOrWhiteSpace(s3.AccessKey)
                    || string.IsNullOrWhiteSpace(s3.SecretKey))
                {
                    throw new InvalidOperationException("Section 'S3' is incomplete. Set ServiceUrl, Region, Bucket, AccessKey and SecretKey.");
                }

                services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(
                    new BasicAWSCredentials(s3.AccessKey, s3.SecretKey),
                    new AmazonS3Config
                    {
                        ServiceURL = s3.ServiceUrl,
                        ForcePathStyle = s3.ForcePathStyle,
                        AuthenticationRegion = s3.Region,
                        RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                        ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
                    }));
                services.AddSingleton<IObjectStorage, S3ObjectStorage>();
            });

            WebApplication app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseSerilogRequestLogging(options =>
            {
                options.GetLevel = (httpContext, _, exception) =>
                {
                    if (httpContext.Request.Path.StartsWithSegments("/swagger")
                        || httpContext.Request.Path.StartsWithSegments("/openapi"))
                    {
                        return LogEventLevel.Verbose;
                    }

                    return exception is not null || httpContext.Response.StatusCode >= 500
                        ? LogEventLevel.Error
                        : LogEventLevel.Information;
                };
                options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
                {
                    if (httpContext.User.GetUserId() is { } userId)
                    {
                        diagnosticContext.Set("userId", userId);
                    }
                };
            });

            app.UseHttpsRedirection();
            app.UseCors(CorsSettings.PolicyName);
            app.UseMiddleware<CsrfCookieMiddleware>();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Auction Service v1");
                options.UseRequestInterceptor("""
                    function (request) {
                        request.headers["X-Requested-With"] = "fetch";
                        return request;
                    }
                    """);
            });

            app.Run();
        }
    }
}
