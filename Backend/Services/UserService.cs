using Dwelio.API.Constants;
using Dwelio.API.Data;
using Dwelio.API.DTOs.Users;
using Dwelio.API.Exceptions;
using Dwelio.API.Helpers;
using Dwelio.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Services;

public class UserService : IUserService
{
    private readonly AppDbContext          _db;
    private readonly ILogger<UserService> _logger;

    public UserService(AppDbContext db, ILogger<UserService> logger)
    {
        _db     = db;
        _logger = logger;
    }

    // ── GET USERS (paginated, filtered) ───────────────────────────────
    public async Task<PagedResult<UserProfileDto>> GetUsersAsync(
        string? search,
        string? role,
        bool?   isActive,
        int     page,
        int     pageSize,
        CancellationToken ct = default)
    {
        var query = _db.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(role))
            query = query.Where(u => u.Role == role);

        if (isActive.HasValue)
            query = query.Where(u => u.IsActive == isActive.Value);

        query = query.OrderBy(u => u.FullName);

        var pagedUsers = await query
            .Select(u => new UserProfileDto
            {
                UserId      = u.UserId,
                FullName    = u.FullName,
                Email       = u.Email,
                PhoneNumber = u.PhoneNumber,
                Role        = u.Role,
                IsActive    = u.IsActive,
                CreatedAt   = u.CreatedAt,
                UpdatedAt   = u.UpdatedAt
            })
            .ToPagedResultAsync(page, pageSize, ct);

        return pagedUsers;
    }

    // ── UPDATE USER STATUS ────────────────────────────────────────────
    public async Task<UserProfileDto> UpdateUserStatusAsync(
        int  targetUserId,
        int  requestingAdminId,
        bool isActive,
        CancellationToken ct = default)
    {
        var user = await _db.Users.FindAsync(new object[] { targetUserId }, ct)
            ?? throw new NotFoundException("User", targetUserId);

        // Prevent admin from deactivating their own account
        if (!isActive && targetUserId == requestingAdminId)
            throw new ForbiddenException("An administrator cannot deactivate their own account.");

        user.IsActive  = isActive;
        user.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Admin {AdminId} set user {TargetId} IsActive={IsActive}",
            requestingAdminId, targetUserId, isActive);

        return new UserProfileDto
        {
            UserId      = user.UserId,
            FullName    = user.FullName,
            Email       = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role        = user.Role,
            IsActive    = user.IsActive,
            CreatedAt   = user.CreatedAt,
            UpdatedAt   = user.UpdatedAt
        };
    }
}
