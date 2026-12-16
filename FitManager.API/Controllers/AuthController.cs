using System.Security.Claims;
using FitManager.API.DTOs;
using FitManager.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;


namespace FitManager.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(AuthService authService) : ControllerBase
{
    private const string CookieName = "fm_token";

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<AuthUserResponse>> Login(LoginRequest request)
    {
        var result = await authService.LoginAsync(request);
        if (result is null) return Unauthorized("Invalid username or password.");

        Response.Cookies.Append(CookieName, result.Token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddHours(8),
            Path = "/api"
        });

        return Ok(new AuthUserResponse(result.Username, result.Role));
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(CookieName, new CookieOptions { Path = "/api" });
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public ActionResult<AuthUserResponse> Me() =>
        Ok(new AuthUserResponse(
            User.FindFirstValue(ClaimTypes.Name)!,
            User.FindFirstValue(ClaimTypes.Role)!));
}