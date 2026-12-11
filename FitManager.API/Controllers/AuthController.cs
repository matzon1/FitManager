using FitManager.API.DTOs;
using FitManager.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace FitManager.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(AuthService authService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var result = await authService.LoginAsync(request);
        if (result is null) return Unauthorized("Invalid username or password.");
        return Ok(result);
    }
}


