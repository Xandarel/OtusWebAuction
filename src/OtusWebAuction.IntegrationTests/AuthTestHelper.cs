using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using OtusWebAuction.BL.Interfaces.User;
using OtusWebAuction.Contracts.Enums;
using OtusWebAuction.Contracts.Options;

namespace OtusWebAuction.IntegrationTests
{
    public static class AuthTestHelper
    {
        public sealed record TestAuthUser(Guid Id);

        public static async Task<TestAuthUser> RegisterUserAsync(
            AuctionWebApplicationFactory factory,
            HttpClient client,
            UserRole role = UserRole.User)
        {
            Guid userId = Guid.NewGuid();

            await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
            IUserRepository userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            await userRepository.EnsureExistsAsync(userId, CancellationToken.None);

            string token = CreateAccessToken(userId, role);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            return new TestAuthUser(userId);
        }

        public static async Task<HttpClient> CreateAuthenticatedClientAsync(
            AuctionWebApplicationFactory factory,
            UserRole role = UserRole.User)
        {
            HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                HandleCookies = true,
            });
            client.DefaultRequestHeaders.Add("X-Requested-With", "fetch");
            await RegisterUserAsync(factory, client, role);
            return client;
        }

        private static string CreateAccessToken(Guid userId, UserRole role)
        {
            JwtOptions jwt = new JwtOptions
            {
                Issuer = "WebAuthAuctionBackend",
                Audience = "WebAuthAuctionClient",
                Key = "mysupersecret_secretsecretsecretkey!123"
            };

            SigningCredentials credentials = new SigningCredentials(
                jwt.GetSymmetricSecurityKey(),
                SecurityAlgorithms.HmacSha256);

            Claim[] claims =
            [
                new(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new(JwtRegisteredClaimNames.Email, $"{userId:N}@example.test"),
                new("Role", role.ToString())
            ];

            JwtSecurityToken token = new JwtSecurityToken(
                issuer: jwt.Issuer,
                audience: jwt.Audience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
