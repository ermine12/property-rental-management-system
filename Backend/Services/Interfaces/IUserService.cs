using Dwelio.API.DTOs.Users;
using Dwelio.API.Helpers;

namespace Dwelio.API.Services.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserProfileDto>> GetUsersAsync(
        string? search,
        string? role,
        bool?   isActive,
        int     page,
        int     pageSize,
        CancellationToken ct = default);

    Task<UserProfileDto> UpdateUserStatusAsync(
        int  targetUserId,
        int  requestingAdminId,
        bool isActive,
        CancellationToken ct = default);
}
