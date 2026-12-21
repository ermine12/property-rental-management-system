using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Dwelio.API.Constants;
using Dwelio.API.Data;
using Dwelio.API.DTOs.Auth;
using Dwelio.API.Entities;
using Dwelio.API.Exceptions;
using Dwelio.API.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Dwelio.API.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext              _db;
    private readonly PasswordHasher<User>      _hasher;
    private readonly IConfiguration            _config;
    private readonly ILogger<AuthService>      _logger;

    public AuthService(
        AppDbContext         db,
        PasswordHasher<User> hasher,
        IConfiguration       config,
        ILogger<AuthService> logger)
    {
        _db     = db;
        _hasher = hasher;
        _config = config;
        _logger = logger;
    }

    // ── REGISTER ──────────────────────────────────────────────────────
    public async Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken ct = default)
    {
        // Only Tenant and Property Owner may self-register
        if (request.Role != Roles.Tenant && request.Role != Roles.Owner)
            throw new BadHttpRequestException(
                "Role must be 'Tenant' or 'Property Owner'.");

        var emailNormalized = request.Email.Trim().ToLowerInvariant();

        var emailExists = await _db.Users
            .AnyAsync(u => u.Email.ToLower() == emailNormalized, ct);

        if (emailExists)
            throw new ConflictException("Email already registered");

        var user = new User
        {
            FullName    = request.FullName.Trim(),
            Email       = request.Email.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            Role        = request.Role,
            IsActive    = true,
            CreatedAt   = DateTime.UtcNow
        };

        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("New user registered: {Email} as {Role}", user.Email, user.Role);

        return new RegisterResponseDto
        {
            UserId   = user.UserId,
            FullName = user.FullName,
            Email    = user.Email,
            Role     = user.Role
        };
    }

    // ── LOGIN ─────────────────────────────────────────────────────────
    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken ct = default)
    {
        var emailNormalized = request.Email.Trim().ToLowerInvariant();

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == emailNormalized, ct);

        // Generic message – do not reveal whether the email exists
        if (user is null)
            throw new UnauthorizedAccessException("Invalid email or password");

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            throw new UnauthorizedAccessException("Invalid email or password");

        if (!user.IsActive)
            throw new ForbiddenException("Your account is deactivated");

        var token     = GenerateJwt(user);
        var expiresAt = DateTime.UtcNow.AddMinutes(
            _config.GetValue<int>("JwtSettings:ExpiresInMinutes", 60));

        _logger.LogInformation("User logged in: {Email}", user.Email);

        return new LoginResponseDto
        {
            AccessToken = token,
            ExpiresAt   = expiresAt,
            User = new AuthUserDto
            {
                UserId   = user.UserId,
                FullName = user.FullName,
                Role     = user.Role
            }
        };
    }

    // ── GET CURRENT USER ─────────────────────────────────────────────
    public async Task<UserProfileDto2> GetCurrentUserAsync(int userId, CancellationToken ct = default)
    {
        var user = await _db.Users.FindAsync(new object[] { userId }, ct)
            ?? throw new NotFoundException("User", userId);

        return MapToProfileDto2(user);
    }

    // ── CHANGE PASSWORD ───────────────────────────────────────────────
    public async Task ChangePasswordAsync(int userId, ChangePasswordRequestDto request, CancellationToken ct = default)
    {
        if (request.NewPassword != request.ConfirmPassword)
            throw new BadHttpRequestException("New password and confirmation password do not match.");

        var user = await _db.Users.FindAsync(new object[] { userId }, ct)
            ?? throw new NotFoundException("User", userId);

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (result == PasswordVerificationResult.Failed)
            throw new BadHttpRequestException("Current password is incorrect.");

        user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
        user.UpdatedAt    = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Password changed for user {UserId}", userId);
    }

    // ── JWT GENERATION ────────────────────────────────────────────────
    private string GenerateJwt(User user)
    {
        var secretKey = _config["JwtSettings:SecretKey"]
            ?? throw new InvalidOperationException("JWT SecretKey is not configured.");

        var key         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new Claim(ClaimTypes.NameIdentifier,   user.UserId.ToString()),
            new Claim(ClaimTypes.Role,              user.Role),
            new Claim(ClaimTypes.Name,              user.FullName),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti,  Guid.NewGuid().ToString())
        };

        var expiresMinutes = _config.GetValue<int>("JwtSettings:ExpiresInMinutes", 60);

        var token = new JwtSecurityToken(
            issuer:             _config["JwtSettings:Issuer"],
            audience:           _config["JwtSettings:Audience"],
            claims:             claims,
            expires:            DateTime.UtcNow.AddMinutes(expiresMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static UserProfileDto2 MapToProfileDto2(User u) => new()
    {
        UserId      = u.UserId,
        FullName    = u.FullName,
        Email       = u.Email,
        PhoneNumber = u.PhoneNumber,
        Role        = u.Role,
        IsActive    = u.IsActive,
        CreatedAt   = u.CreatedAt,
        UpdatedAt   = u.UpdatedAt
    };
}
