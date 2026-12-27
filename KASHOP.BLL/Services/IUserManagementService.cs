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
    }
}
