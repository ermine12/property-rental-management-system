namespace Dwelio.API.DTOs.Users;

/// <summary>Safe user profile – never includes PasswordHash.</summary>
public class UserProfileDto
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
