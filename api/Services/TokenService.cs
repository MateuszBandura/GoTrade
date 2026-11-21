using System.Buffers.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using api.Entities;
using api.Interfaces;
using Microsoft.IdentityModel.Tokens;
namespace api.Services;

public class TokenService(IConfiguration config) : ITokenService
{
    public string CreateToken(AppUser user)
    {
        var tokenKey = config["TokenKey"] ?? throw new Exception("Unable to get token key");

        if (tokenKey.Length < 64) throw new Exception("Token key needs to be atleast 64 characters");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(tokenKey));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName!)
        };

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.Add(AuthSettings.AccessTokenLifetime),
            SigningCredentials = creds
        };

        var tokenHandler = new JwtSecurityTokenHandler();

        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }

    public (string Token, string Hash) CreateRefreshToken()
    {
        // 64 random bytes from a cryptographic generator - not Random(), which is predictable.
        // Base64Url: safe in a cookie, no '+', '/' or '='
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(64));

        return (token, HashRefreshToken(token));
    }

    // Plain SHA-256, no salt and no slow hash (unlike passwords): the token is 64 random bytes,
    // there is nothing to guess. Hex gives a fixed 64-character string for the unique index.
    public string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
