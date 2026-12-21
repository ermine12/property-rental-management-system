using Dwelio.API.DTOs.Auth;

namespace Dwelio.API.Services.Interfaces;

public interface IAuthService
{
    Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken ct = default);
    Task<LoginResponseDto>    LoginAsync(LoginRequestDto request, CancellationToken ct = default);
    Task<UserProfileDto2>     GetCurrentUserAsync(int userId, CancellationToken ct = default);
    Task                      ChangePasswordAsync(int userId, ChangePasswordRequestDto request, CancellationToken ct = default);
}

// Inner return type for GetCurrentUser (uses profile DTO)
public class UserProfileDto2
{
    public int      UserId      { get; set; }
    public string   FullName    { get; set; } = string.Empty;
    public string   Email       { get; set; } = string.Empty;
    public string   PhoneNumber { get; set; } = string.Empty;
    public string   Role        { get; set; } = string.Empty;
    public bool     IsActive    { get; set; }
    public DateTime CreatedAt   { get; set; }
    public DateTime? UpdatedAt  { get; set; }
}
