using GameBackend.Application.DTOs.Auth;

namespace GameBackend.Application.Interfaces;

public interface IFirebaseAuthService
{
    Task<FirebaseUserDto> VerifyIdTokenAsync(string idToken);
}
