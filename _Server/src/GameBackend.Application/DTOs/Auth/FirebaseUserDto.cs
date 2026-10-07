namespace GameBackend.Application.DTOs.Auth;

public class FirebaseUserDto
{
    public string Uid { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Name { get; set; }
    public string? Picture { get; set; }
}
