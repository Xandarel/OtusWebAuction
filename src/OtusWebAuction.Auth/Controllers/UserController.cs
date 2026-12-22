using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OtusWebAuction.Auth.BL.Interfaces;
using OtusWebAuction.Auth.BL.Users;
using OtusWebAuction.Auth.BL.Users.Dto;
using OtusWebAuction.Auth.BL.Users.Login;
using OtusWebAuction.Auth.BL.Users.Register;
using OtusWebAuction.Auth.BL.Users.Update;
using OtusWebAuction.Auth.Security;

namespace OtusWebAuction.Auth.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class UserController(
        IUserHandler userHandler,
        JwtTokenFactory jwtTokenFactory,
        ILogger<UserController> logger) : ControllerBase
    {
        [AllowAnonymous]
        [HttpPost("RegisterUser")]
        public async Task<ActionResult<AuthResponse>> Register(RegisterUserRequest request, CancellationToken ct)
        {
            AuthUserDto result = await userHandler.RegisterUser(request, ct);
            if (result.Status != UserStatus.Created)
            {
                return ToError(result);
            }

            string token = jwtTokenFactory.Create(result.Responce!);
            SetAccessTokenCookie(Response, token, Request.IsHttps);

            return Ok(new AuthResponse(result.Responce!));
        }

        [AllowAnonymous]
        [HttpPost("Login")]
        public async Task<ActionResult<AuthResponse>> Login(LoginUserRequest request, CancellationToken ct)
        {
            AuthUserDto result = await userHandler.LoginUser(request, ct);
            if (result.Status != UserStatus.Login)
            {
                return ToError(result);
            }

            string token = jwtTokenFactory.Create(result.Responce!);
            SetAccessTokenCookie(Response, token, Request.IsHttps);

            return Ok(new AuthResponse(result.Responce!));
        }

        [Authorize]
        [HttpGet("GetMe")]
        public async Task<ActionResult<UserDto>> GetMe(CancellationToken ct)
        {
            if (User.GetUserId() is not { } userId)
            {
                return Unauthorized();
            }

            UserDto? user = await userHandler.GetByIdAsync(userId, ct);
            if (user is null)
            {
                return NotFound();
            }

            return Ok(user);
        }

        [HttpPost("Logout")]
        public IActionResult LogOut()
        {
            bool https = Request.IsHttps;
            Response.Cookies.Delete("access_token", new CookieOptions
            {
                HttpOnly = true,
                Secure = https,
                SameSite = https ? SameSiteMode.None : SameSiteMode.Lax,
                Path = "/",
            });
            return Ok();
        }

        [Authorize]
        [HttpPatch("UpdateUser")]
        public async Task<ActionResult<UserDto>> UpdateUser(UpdateUserRequest request, CancellationToken ct)
        {
            if (User.GetUserId() is not { } userId)
            {
                logger.LogWarning("UpdateUser отклонён: в токене нет корректного sub");
                return Unauthorized();
            }

            AuthUserDto result = await userHandler.UpdateUser(userId, request, ct);

            return result.Status == UserStatus.Updated
                ? Ok(result.Responce)
                : ToError(result);
        }

        private ActionResult ToError(AuthUserDto result) => result.Status switch
        {
            UserStatus.EmailAlreadyExists => Conflict(result.Message),
            UserStatus.LoginFailed => Unauthorized(result.Message),
            UserStatus.UserNotFound => NotFound(result.Message),
            _ => BadRequest(result.Message)
        };

        private void SetAccessTokenCookie(HttpResponse response, string token, bool isHttps)
        {
            response.Cookies.Append("access_token", token, new CookieOptions
            {
                HttpOnly = true,
                Secure = isHttps,
                SameSite = isHttps ? SameSiteMode.None : SameSiteMode.Lax,
                Path = "/",
                MaxAge = TimeSpan.FromHours(1)
            });
        }
    }
}
