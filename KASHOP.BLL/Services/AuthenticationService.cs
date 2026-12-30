using Microsoft.AspNetCore.Identity;
using KASHOP.BLL.Common;
using KASHOP.DAL.Dto;
using KASHOP.DAL.Models;
using KASHOP.DAL.Repository;
using Mapster;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;


namespace KASHOP.BLL.Services
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly ITokenService _tokenService;
        private readonly IConfiguration _config;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<AuthenticationService> _logger;
        private readonly SignInManager<ApplicationUser> _signInManager;
        public AuthenticationService(UserManager<ApplicationUser> userManager, IEmailSender emailSender, ITokenService tokenService, IConfiguration config, IUnitOfWork unitOfWork, ILogger<AuthenticationService> logger, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _tokenService = tokenService;
            _emailSender = emailSender;
            _config = config;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _signInManager = signInManager;
        }

        public async Task<Result<bool>> RegisterAsync(RegisterRequest request)
        {

            var user = request.Adapt<ApplicationUser>();
            var result = await _userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
                return Result<bool>.Fail("User registration failed", result.Errors.Select(e => e.Description).ToList());
            //return new Result<bool>
            //    {
            //        Success = false,
            //        Message = "User registration failed",
            //        Data = false,
            //        Errors = result.Errors.Select(e => e.Description).ToList()
            //    };

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            //this will convert each character in the token to its ASCII value and then convert it to a string representation of that value, separated by dashes.
            token = Uri.EscapeDataString(token);
            var emailUrl = $"https://localhost:7214/api/Account/ConfirmEmail?token={token}&userId={user.Id}";
            await _emailSender.SendEmailAsync(
                request.Email,
                "Welcome to KASHOP",
                $@"
                <div style='font-family: Arial, sans-serif; max-width: 600px; margin: auto; padding: 20px; border: 1px solid #eee; border-radius: 10px;'>
        
                    <h2 style='color: #DB4444; text-align: center;'>
                        Welcome to KASHOP 
                    </h2>

                    <p style='font-size: 16px; color: #555;'>
                        Thank you for registering with <strong>KASHOP</strong>.
                    </p>

                    <p style='font-size: 16px; color: #555;'>
                        Please confirm your email address by clicking the button below:
                    </p>

                    <div style='text-align: center; margin: 30px 0;'>
                        <a href='{emailUrl}'
                            style='background-color: #DB4444;
                                    color: white;
                                    text-decoration: none;
                                    padding: 12px 24px;
                                    border-radius: 6px;
                                    display: inline-block;
                                    font-weight: bold;'>
                            Confirm Email
                        </a>
                    </div>

                    <p style='font-size: 14px; color: #888;'>
                        If you didn't create this account, you can safely ignore this email.
                    </p>

                    <hr />

                    <p style='font-size: 12px; color: #999; text-align: center;'>
                        © 2026 KASHOP. All rights reserved.
                    </p>

                </div>"
            );

            return Result<bool>.Ok(true, "User registered successfully. Please check your email to confirm your account.");
            //return new Result<bool>
            //{
            //    Success = true,
            //    Message = "User registered successfully. Please check your email to confirm your account.",
            //    Data = true,
            //    Errors = null
            //};

        }

        public async Task<Result<bool>> ConfirmEmail(ConfirmEmailRequest request)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user is null)
            {
                return Result<bool>.Fail("User not found");
                //return new Result<bool>
                //{
                //    Success = false,
                //    Message = "User not found",
                //    Data = false
                //};
            }

            // Decode the token from the query string(return to its original shape)
            request.Token = Uri.UnescapeDataString(request.Token);
            var result = await _userManager.ConfirmEmailAsync(user, request.Token);
            return Result<bool>.Ok(result.Succeeded, result.Succeeded ? "Email confirmed successfully" : "Email confirmation failed");
            //return new Result<bool>
            //{
            //    Success = result.Succeeded,
            //    Message = result.Succeeded ? "Email confirmed successfully" : "Email confirmation failed",
            //    Data = result.Succeeded,
            //};                                   
        }

        public async Task<Result<AuthTokens>> LoginAsync(LoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user is null)
            {
                return Result<AuthTokens>.Fail("Invalid Email");
                //return new Result<LoginResponse>
                //{
                //    Success = false,
                //    Message = "Invalid Email"
                //};
            }

            if (!await _userManager.IsEmailConfirmedAsync(user))
            {
                return Result<AuthTokens>.Fail("Email not confirmed. Please check your email to confirm your account.");
                //return new Result<LoginResponse>
                //{
                //    Success = false,
                //    Message = "Email not confirmed. Please check your email to confirm your account."
                //};
            }

            var PasswordValid = await _userManager.CheckPasswordAsync(user, request.Password);
            if (!PasswordValid)
            {
                return Result<AuthTokens>.Fail("Invalid Password");
            }
            
            var signInResult = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
            if (signInResult.IsLockedOut) return Result<AuthTokens>.Fail("User account is locked. Please try again later.");
            
            if (!signInResult.Succeeded)
            {
                return Result<AuthTokens>.Fail("Invalid Password");
            }

            if (user.BlockUntil.HasValue && user.BlockUntil > DateTimeOffset.UtcNow)
            {
                return Result<AuthTokens>.Fail($"User account is blocked until {user.BlockUntil.Value}. Reason: {user.BlockReason}");
            }

            var token = await _tokenService.GenerateJwt(user);
            var refreshToken = _tokenService.GenerateRefreshToken();
            var expireAt = DateTime.UtcNow.AddDays(int.Parse(_config["ApiSettings:RefreshTokenDays"]));

            await _unitOfWork.RefreshTokens.CreateAsync(new RefreshToken
            {
                TokenHash = _tokenService.HashToken(refreshToken),
                ExpireAt = expireAt,
                UserId = user.Id
            });
            await _unitOfWork.CompleteAsync();

            return Result<AuthTokens>.Ok(new AuthTokens
            {
                AccessToken = token,
                RefreshToken = refreshToken,
                RefreshTokenExpireAt = expireAt
            });

            //return new Result<AuthTokens>
            //{
            //    Success = true,
            //    Message = "Login successful",
            //    Data = new AuthTokens
            //    {
            //        AccessToken = await _tokenService.GenerateJwt(user)
            //    }
            //};                   

        }
        //private async Task<string> GenerateJwt(ApplicationUser user)
        //{
        //    var roles = await _userManager.GetRolesAsync(user);
        //    var userClaims = new List<Claim>()
        //    {
        //        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        //        new Claim(ClaimTypes.Name, user.UserName),
        //        new Claim(ClaimTypes.Email, user.Email),
        //        new Claim(ClaimTypes.Role, string.Join(",",roles))
        //    };
        //    var securitykey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["ApiSettings:SecretKey"]));

        //    var creds = new SigningCredentials(securitykey, SecurityAlgorithms.HmacSha256);

        //    var token = new JwtSecurityToken(
        //        issuer: _config["ApiSettings:issuer"],
        //        audience: _config["ApiSettings:audience"],
        //        claims: userClaims,
        //        expires: DateTime.Now.AddDays(20),
        //        signingCredentials: creds
        //    );

        //    return new JwtSecurityTokenHandler().WriteToken(token);


        //}

        public async Task<Result<string>> RefreshAsync(string refreshToken)
        {
            var tokenHash = _tokenService.HashToken(refreshToken);
            var storedToken = await _unitOfWork.RefreshTokens.GetOne(
                filter: t => t.TokenHash == tokenHash,
                includes: [nameof(RefreshToken.User)]
            );

            if (storedToken is null || !storedToken.IsActive)
            {
                _logger.LogWarning("Refresh Failed : invalid or expired refresh token");
                return Result<string>.Fail("Invalid or expired refresh token");
            }

            var accessToken = await _tokenService.GenerateJwt(storedToken.User);
            return Result<string>.Ok(accessToken, "Access token refreshed successfully");
        }

        public async Task<Result<bool>> LogoutAsync(string refreshToken)
        {
            var tokenHash = _tokenService.HashToken(refreshToken);
            var storedToken = await _unitOfWork.RefreshTokens.GetOne(
                filter: t => t.TokenHash == tokenHash,
                includes: [nameof(RefreshToken.User)]
            );
            if (storedToken is null || !storedToken.IsActive)
            {
                return Result<bool>.Ok(true);
            }
            storedToken.RevokedAt = DateTime.UtcNow;
            await _unitOfWork.CompleteAsync();
            return Result<bool>.Ok(true);
        }
    }
}
