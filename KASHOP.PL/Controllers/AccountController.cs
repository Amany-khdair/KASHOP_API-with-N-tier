using KASHOP.BLL.Services;
using KASHOP.DAL.Dto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace KASHOP.PL.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private readonly IAuthenticationService _authenticationService;
        private const string RefreshTokenCookie = "refreshToken";

        public AccountController(IAuthenticationService authenticationService)
        {
            _authenticationService = authenticationService;
        }
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var result = await _authenticationService.RegisterAsync(request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var result = await _authenticationService.LoginAsync(request);
            if (!result.Success) return BadRequest(result);
            
            var tokens = result.Data;
            setRefreshTokenCookies(tokens.RefreshToken, tokens.RefreshTokenExpireAt);
            return Ok(new LoginResponse { AccessToken = tokens.AccessToken });
        }
     

        [HttpGet("confirmEmail")]
        public async Task<IActionResult> ConfirmEmail([FromQuery] ConfirmEmailRequest request)
        {
            //Console.WriteLine(request.Token);   
            var result = await _authenticationService.ConfirmEmail(request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh()
        {
            var refreshToken = Request.Cookies[RefreshTokenCookie];
            if (string.IsNullOrEmpty(refreshToken))
            {
                return Unauthorized(new { errors = new [] { "Refresh token is missing" } });
            }

            var result = await _authenticationService.RefreshAsync(refreshToken);
            if (!result.Success)
            {
                return Unauthorized(result);
            }
            return Ok(new LoginResponse { AccessToken = result.Data });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var refreshToken = Request.Cookies[RefreshTokenCookie];
            if (string.IsNullOrEmpty(refreshToken))
            {
                await _authenticationService.LogoutAsync(refreshToken);
            }
            deleteRefreshTokenCookies();
            return NoContent();
        }

        //helper
        private void setRefreshTokenCookies(string refreshToken, DateTime expireAt)
        {
            var cookiesOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = expireAt,
                Path = "/api/Account"
            };
            Response.Cookies.Append(RefreshTokenCookie, refreshToken, cookiesOptions);
        }

        private void deleteRefreshTokenCookies()
        {
            var cookiesOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,                
                Path = "/api/Account"
            };
            Response.Cookies.Delete(RefreshTokenCookie, cookiesOptions);
        }
    }
}
