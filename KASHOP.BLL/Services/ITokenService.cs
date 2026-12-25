using KASHOP.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KASHOP.BLL.Services
{
    public interface ITokenService
    {
        Task<string> GenerateJwt(ApplicationUser user);
        string GenerateRefreshToken();
        string HashToken(string token);
    }
}
