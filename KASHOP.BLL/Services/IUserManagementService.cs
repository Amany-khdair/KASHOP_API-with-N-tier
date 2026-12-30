using KASHOP.DAL.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KASHOP.BLL.Services
{
    public interface IUserManagementService
    {
        Task<List<UserResponse>> GetUsersAsync(CancellationToken cancellationToken = default);
        Task<Result<bool>> BlockUserAsync(string userId, BlockUserRequest request, string currentUserId);
        Task<Result<bool>> UnblockUserAsync(string userId, string currentUserId);
        Task<Result<bool>> ChangeRoleAsync(string userId, string currentUserId, ChangeRoleRequest request);
    }

}
