using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sequis.Api.Contracts;
using Sequis.Application.Dto;
using Sequis.Application.Interfaces;

namespace Sequis.Api.Controllers;

/// <summary>Handles account registration and token lifecycle requests.</summary>
[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{

    /// <summary>Registers a new account.</summary>
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<RegisteredUser>>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var registeredUser = await authService.RegisterAsync(
            request.UserName,
            request.Password,
            cancellationToken);
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<RegisteredUser>.Success(registeredUser));
    }

    /// <summary>Authenticates a user and issues a token pair.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthTokens>>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var tokens = await authService.LoginAsync(
            request.UserName,
            request.Password,
            cancellationToken);
        return Ok(ApiResponse<AuthTokens>.Success(tokens));
    }

    /// <summary>Rotates a refresh token and issues a new access token.</summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<ApiResponse<AuthTokens>>> Refresh(
        RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var tokens = await authService.RefreshAsync(request.RefreshToken, cancellationToken);
        return Ok(ApiResponse<AuthTokens>.Success(tokens));
    }

    /// <summary>Revokes a refresh token and signs the user out.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        LogoutRequest request,
        CancellationToken cancellationToken)
    {
        await authService.LogoutAsync(request.RefreshToken, cancellationToken);
        return NoContent();
    }
}
