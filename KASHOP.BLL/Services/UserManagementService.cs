using KASHOP.BLL.Common;
using KASHOP.DAL.Dto;
using KASHOP.DAL.Models;
using KASHOP.DAL.Repository;
using Mapster;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KASHOP.BLL.Services
{
    public class UserManagementService : IUserManagementService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<UserManagementService> _logger;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UserManagementService(UserManager<ApplicationUser> userManager, IUnitOfWork unitOfWork, ILogger<UserManagementService> logger, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _roleManager = roleManager;
        }
        public async Task<List<UserResponse>> GetUsersAsync(CancellationToken cancellationToken = default)
        {
            var users = await _userManager.Users.AsNoTracking().ToListAsync(cancellationToken);
            var response = new List<UserResponse>();
            foreach (var user in users)
            {
                var role = await _userManager.GetRolesAsync(user);
                var userResponse = user.Adapt<UserResponse>();
                userResponse.Role = role.FirstOrDefault();
                userResponse.IsBlocked = IsBlocked(user);
                response.Add(userResponse);
            }
            return response;
        }

        private static bool IsBlocked(ApplicationUser user)
        {
            return user.BlockUntil.HasValue &&
                user.BlockUntil.Value > DateTimeOffset.UtcNow;
        }

        public async Task<Result<bool>> BlockUserAsync(string userId, BlockUserRequest request, string currentUserId)
        {
            if (userId == currentUserId)
                return Result<bool>.Fail("You cannot block yourself.");

            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
                return Result<bool>.Fail("User not found.");

            if (IsBlocked(user))
                return Result<bool>.Fail("User is already blocked.");

            var targetRoles = await _userManager.GetRolesAsync(user);
            if (targetRoles.Contains(AppRoles.SuperAdmin))
                return Result<bool>.Fail("SuperAdmin Can't be blocked.");

            if (targetRoles.Contains(AppRoles.Admin))
            {
                var currentUser = await _userManager.FindByIdAsync(currentUserId);
                var isSuperAdmin = currentUserId is not null && await _userManager.IsInRoleAsync(currentUser, AppRoles.SuperAdmin);

                if (currentUser is null)
                    return Result<bool>.Fail("Current user not found.");

                if (!isSuperAdmin)
                    return Result<bool>.Fail("Only SuperAdmin can block an Admin.");
            }

            var blockedUntil = request.DurationInDays is null ? DateTimeOffset.MaxValue
                : DateTimeOffset.UtcNow.AddDays(request.DurationInDays.Value);

            user.BlockUntil = blockedUntil;
            user.BlockReason = request.Reason;
            user.LockoutEnd = blockedUntil;

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
                return Result<bool>.Fail(
                    string.Join(", ", updateResult.Errors.Select(e => e.Description))
                );

            await RevokeRefreshTokenAsync(userId);
            _logger.LogWarning("User {UserId} has been blocked by {AdminId} until {BlockedUntil}. Reason: {Reason}", userId, currentUserId, blockedUntil, request.Reason);
            return Result<bool>.Ok(true);
        }

        public async Task<Result<bool>> UnblockUserAsync(string userId, string currentUserId)
        {
            if (userId == currentUserId)
                return Result<bool>.Fail("You cannot unblock yourself.");

            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
                return Result<bool>.Fail("User not found.");

            if (!IsBlocked(user))
                return Result<bool>.Fail("User is not blocked.");

            var targetRoles = await _userManager.GetRolesAsync(user);
            if (targetRoles.Contains(AppRoles.Admin))
            {
                var currentUser = await _userManager.FindByIdAsync(currentUserId);
                if (currentUser is null)
                    return Result<bool>.Fail("Current user not found.");

                var isSuperAdmin = currentUserId is not null && await _userManager.IsInRoleAsync(currentUser, AppRoles.SuperAdmin);
                if (!isSuperAdmin)
                    return Result<bool>.Fail("Only SuperAdmin can unblock an Admin.");
            }
            user.BlockUntil = null;
            user.BlockReason = null;
            user.LockoutEnd = null;
            user.AccessFailedCount = 0; // Reset the access failed count when unblocking

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
                return Result<bool>.Fail(
                    string.Join(", ", updateResult.Errors.Select(e => e.Description))
                );

            _logger.LogWarning("User {UserId} has been unblocked by {AdminId}.", userId, currentUserId);
            
            return Result<bool>.Ok(true);
        }

        public async Task<Result<bool>> ChangeRoleAsync(string userId, string currentUserId, ChangeRoleRequest request)
        {
            if (userId == currentUserId)
                return Result<bool>.Fail("You cannot change your own role.");

            var role = await _roleManager.FindByNameAsync(request.Role);
            if (role is null)
                return Result<bool>.Fail($"Role {request.Role} does not exist.");

            var newRole = role.Name;
            
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
                return Result<bool>.Fail("User not found.");
            
            var currentRoles = await _userManager.GetRolesAsync(user);

            if(currentRoles.Count == 1 && currentRoles[0] == request.Role)
                return Result<bool>.Ok(true, "User already has this role.");

            //await _userManager.RemoveFromRolesAsync(user, currentRoles);
            //await _userManager.AddToRoleAsync(user, newRole);

            // Add the new role first
            if (!currentRoles.Contains(newRole))
            {
                var addResult = await _userManager.AddToRoleAsync(user, newRole);

                if (!addResult.Succeeded)
                    return Result<bool>.Fail(
                        "Failed to assign new role.",
                        addResult.Errors.Select(e => e.Description).ToList()
                    );
            }

            // Remove the old roles
            var rolesToRemove = currentRoles
                .Where(r => r != newRole)
                .ToList();

            if (rolesToRemove.Any())
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);

                if (!removeResult.Succeeded)
                {
                    // Rollback the newly added role if removal failed
                    if (!currentRoles.Contains(newRole))
                        await _userManager.RemoveFromRoleAsync(user, newRole);

                    return Result<bool>.Fail(
                        "Failed to remove previous roles.",
                        removeResult.Errors.Select(e => e.Description).ToList()
                    );
                }
            }

            await RevokeRefreshTokenAsync(user.Id);
            return Result<bool>.Ok(true, "User role changed successfully.");

        }        

        //helper method 
        private async Task RevokeRefreshTokenAsync(string userId)
        {
            var activeTokens = await _unitOfWork.RefreshTokens.GetAllAsync(
                filter: t => t.UserId == userId
                && t.RevokedAt == null
                && t.ExpireAt > DateTime.UtcNow
                );

            foreach (var token in activeTokens)
            {
                token.RevokedAt = DateTime.UtcNow;
            }
            await _unitOfWork.CompleteAsync();

        }
    }
}
