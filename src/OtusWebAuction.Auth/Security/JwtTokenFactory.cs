using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OtusWebAuction.Auth.BL.Users.Dto;
using OtusWebAuction.Contracts.Options;

namespace OtusWebAuction.Auth.Security
{
    public sealed class JwtTokenFactory(IOptions<JwtOptions> jwtOptions)
    {
        public string Create(UserDto user)
        {
            JwtOptions jwt = jwtOptions.Value;
            SigningCredentials credentials = new SigningCredentials(
                jwt.GetSymmetricSecurityKey(),
                SecurityAlgorithms.HmacSha256);

            Claim[] claims =
            [
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Email, user.Email),
                new("Role", user.Role.ToString())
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
