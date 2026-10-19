using GameBackend.Domain.Entities;

namespace GameBackend.Application.Interfaces;

public interface IRefreshTokenService
{
    Task<string> CreateRefreshTokenAsync(Guid userId);
    Task<User> ValidateAndRevokeRefreshTokenAsync(string refreshToken);
    Task RevokeAllForUserAsync(Guid userId);
}
