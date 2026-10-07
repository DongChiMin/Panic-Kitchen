using GameBackend.Domain.Entities;

namespace GameBackend.Application.Interfaces;

public interface IJwtService
{
    string GenerateAccessToken(User user);
}
