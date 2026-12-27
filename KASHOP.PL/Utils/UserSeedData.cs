using KASHOP.BLL.Common;
using KASHOP.DAL.Models;
using Microsoft.AspNetCore.Identity;

namespace KASHOP.PL.Utils
{
    public class UserSeedData : ISeedData
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;
        public UserSeedData(UserManager<ApplicationUser> userManager, IConfiguration configuration)
        {
            _userManager = userManager;
            _configuration = configuration;
        }

        public async Task DataSeed()
        {
            Console.WriteLine("USER SEED DATA STARTED!");
            await CreateUserAsync("superAdmin@kashop.com", _configuration["SeedUsers:SuperAdminPassword"], "SuperAdmin", "Super Administrator", AppRoles.SuperAdmin);
            await CreateUserAsync("admin@kashop.com", _configuration["SeedUsers:AdminPassword"], "Admin", "Administrator", AppRoles.Admin);
            await CreateUserAsync("Amany@kashop.com", _configuration["SeedUsers:AdminPassword"], "Amany", "AdminAmany", AppRoles.Admin);
            await CreateUserAsync("user@kashop.com", _configuration["SeedUsers:UserPassword"], "User", "Regular User", AppRoles.User);
        }       

        private async Task CreateUserAsync(string email, string password, string userName, string fullName, string role)
        {
            Console.WriteLine($"Trying to create: {email}");
            Console.WriteLine($"Username: {userName}");
            if (await _userManager.FindByEmailAsync(email) != null || await _userManager.FindByNameAsync(userName) != null) return; // User already exists            
            Console.WriteLine($"Creating user: {email}");
            var user = new ApplicationUser
            {
                Email = email,
                UserName = userName,
                FullName = fullName,
                PhoneNumber = "1234567890",
                City = "Sample City",
                EmailConfirmed = true
            };
            
            var createResult = await _userManager.CreateAsync(user, password); 
            if(!createResult.Succeeded)            
                throw new InvalidOperationException($"Failed to seed user {email}: {GetErrors(createResult)}");
            
            Console.WriteLine($"Create result: {createResult.Succeeded}");
            Console.WriteLine(GetErrors(createResult));
            
            var roleResult = await _userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)            
                throw new InvalidOperationException($"Failed to assign role {role} to user {email}: {GetErrors(roleResult)}");            
        }       
        private static string GetErrors(IdentityResult result)
        {
            return string.Join(", ", result.Errors.Select(e => e.Description));
        }
    }
}
