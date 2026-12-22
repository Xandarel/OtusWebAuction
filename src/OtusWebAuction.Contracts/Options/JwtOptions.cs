using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace OtusWebAuction.Contracts.Options
{
    public sealed class JwtOptions
    {
        public const string SectionName = "Jwt";
        public required string Issuer { get; init; }
        public required string Audience { get; init; }

        public required string Key { get; init; }
        public SymmetricSecurityKey GetSymmetricSecurityKey() =>
            new(Encoding.UTF8.GetBytes(Key));
    }
}
