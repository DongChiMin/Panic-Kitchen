using FirebaseAdmin;
using FirebaseAdmin.Auth;
using GameBackend.Application.DTOs.Auth;
using GameBackend.Application.Interfaces;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Configuration;

namespace GameBackend.Infrastructure.Services;

public class FirebaseAuthService : IFirebaseAuthService
{
    private readonly IConfiguration _config;

    public FirebaseAuthService(IConfiguration config)
    {
        _config = config;
        EnsureFirebaseInitialized();
    }

    private void EnsureFirebaseInitialized()
    {
        if (FirebaseApp.DefaultInstance != null) return;

        var credentialPath = _config["FIREBASE_CREDENTIAL_PATH"] ?? _config["Firebase:CredentialPath"];
        if (!string.IsNullOrEmpty(credentialPath) && File.Exists(credentialPath))
        {
            FirebaseApp.Create(new AppOptions
            {
                Credential = GoogleCredential.FromFile(credentialPath)
            });
        }
        else
        {
            FirebaseApp.Create(new AppOptions
            {
                Credential = GoogleCredential.GetApplicationDefault()
            });
        }
    }

    public async Task<FirebaseUserDto> VerifyIdTokenAsync(string idToken)
    {
        FirebaseToken decodedToken;
        try
        {
            decodedToken = await FirebaseAuth.DefaultInstance.VerifyIdTokenAsync(idToken);
        }
        catch
        {
            throw new Exception("Invalid Firebase token");
        }

        var email = decodedToken.Claims.TryGetValue("email", out var emailClaim) ? emailClaim?.ToString() : null;
        var name = decodedToken.Claims.TryGetValue("name", out var nameClaim) ? nameClaim?.ToString() : null;
        var picture = decodedToken.Claims.TryGetValue("picture", out var picClaim) ? picClaim?.ToString() : null;

        return new FirebaseUserDto
        {
            Uid = decodedToken.Uid,
            Email = email,
            Name = name,
            Picture = picture
        };
    }
}
