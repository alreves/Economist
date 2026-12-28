using System.Security.Claims;
using Auth.Data;
using Auth.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Auth.Controllers;

public class AccountController : Controller
{
    private readonly AuthDbContext _db;

    public AccountController(AuthDbContext db)
    {
        _db = db;
    }

    public class LoginRequest
    {
        public string UserName { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }

    [HttpPost("api/account/login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest? request)
    {
        if (request is null
            || string.IsNullOrWhiteSpace(request.UserName)
            || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { error = "Укажите имя пользователя и пароль." });
        }

        var userName = request.UserName.Trim();
        var user = await _db.Users.FirstOrDefaultAsync(x => x.UserName == userName);
        if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { error = "Неверное имя пользователя или пароль." });
        }

        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim(ClaimTypes.GivenName, user.DisplayName ?? user.UserName),
            },
            AuthConstants.CookieScheme);

        var properties = new AuthenticationProperties { IsPersistent = true };
        await HttpContext.SignInAsync(AuthConstants.CookieScheme, new ClaimsPrincipal(identity), properties);

        return Ok(new { userName = user.UserName, displayName = user.DisplayName });
    }

    [HttpGet("api/account/me")]
    public async Task<IActionResult> Me()
    {
        var result = await HttpContext.AuthenticateAsync(AuthConstants.CookieScheme);
        if (!result.Succeeded)
        {
            return Unauthorized();
        }

        var userId = result.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var user = userId is null ? null : await _db.Users.FirstOrDefaultAsync(x => x.Id.ToString() == userId);
        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(new { userName = user.UserName, displayName = user.DisplayName });
    }

    [HttpPost("api/account/logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(AuthConstants.CookieScheme);
        return Ok(new { ok = true });
    }
}
