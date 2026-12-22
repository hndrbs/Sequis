using Sequis.Application.Dto;
using Sequis.Domain;

namespace Sequis.Application.Interfaces;

public interface ITokenService
{
    AccessToken CreateAccessToken(User user, DateTimeOffset issuedAt);
    RefreshTokenSecret CreateRefreshToken(DateTimeOffset issuedAt);
    string HashRefreshToken(string refreshToken);
}
