
using KASHOP.BLL.Services;
using KASHOP.DAL.Dto;
using KASHOP.PL.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KASHOP.PL.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly IUserManagementService _userManagementService;

        public UsersController(IUserManagementService userManagementService)
        {
            _userManagementService = userManagementService;
        }

        // Get all users
        [HttpGet]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> GetUsers(
            CancellationToken cancellationToken)
        {
            var users = await _userManagementService.GetUsersAsync(
                cancellationToken);

            return Ok(users);
        }

        // Block user
        [HttpPut("{userId}/block")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> BlockUser(
            string userId,
            [FromBody] BlockUserRequest request)
        {
            var currentUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (currentUserId is null)
                return Unauthorized();

            var result = await _userManagementService.BlockUserAsync(
                userId,
                request,
                currentUserId);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        // Unblock user
        [HttpPut("{userId}/unblock")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> UnblockUser(string userId)
        {
            var currentUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (currentUserId is null)
                return Unauthorized();

            var result = await _userManagementService.UnblockUserAsync(
                userId,
                currentUserId);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        // Change user role
        [HttpPut("{userId}/role")]
        [Authorize(Policy = AppPolicies.SuperAdminOnly)]
        public async Task<IActionResult> ChangeRole(
            string userId,
            [FromBody] ChangeRoleRequest request)
        {
            var currentUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (currentUserId is null)
                return Unauthorized();

            var result = await _userManagementService.ChangeRoleAsync(
                userId,
                currentUserId,
                request);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
