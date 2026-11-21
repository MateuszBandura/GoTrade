using api.Entities;

namespace api.Interfaces;

public interface ITokenService
{
    // Short-lived JWT, sent by the client as "Authorization: Bearer ..."
    string CreateToken(AppUser user);

    // Random refresh token: Token goes to the cookie, Hash goes to the DB
    (string Token, string Hash) CreateRefreshToken();

    // Hash of a token coming back from the cookie, to look it up in the DB
    string HashRefreshToken(string token);
}
