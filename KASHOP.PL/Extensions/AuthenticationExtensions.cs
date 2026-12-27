using KASHOP.BLL.Common;
using KASHOP.DAL.Data;
using KASHOP.DAL.Models;
using KASHOP.PL.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace KASHOP.PL.Extensions
{
    public static class AuthenticationExtensions
    {
        public static IServiceCollection AddJwtAuthenticationServices(this IServiceCollection Services, IConfiguration Configuration)
        {
            Services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.Zero, 
                    ValidIssuer = Configuration["ApiSettings:issuer"],
                    ValidAudience = Configuration["ApiSettings:audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Configuration["ApiSettings:SecretKey"])),
                };
            });

            Services.AddAuthorization(options =>
            {
                options.AddPolicy(AppPolicies.AdminOnly, policy =>
                    policy.RequireRole(AppRoles.Admin, AppRoles.SuperAdmin));

                options.AddPolicy(AppPolicies.SuperAdminOnly, policy =>
                    policy.RequireRole(AppRoles.SuperAdmin));

                //options.AddPolicy("AuthenticatedUser", policy =>
                //    policy.RequireAuthenticatedUser());
            });
            return Services;
        }
    }
}
