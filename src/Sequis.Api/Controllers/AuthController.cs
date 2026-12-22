using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sequis.Api.Contracts;
using Sequis.Application.Dto;
using Sequis.Application.Exceptions;
using Sequis.Application.Interfaces;

namespace Sequis.Api.Controllers;

/// <summary>Handles account registration and token lifecycle requests.</summary>
[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    private readonly IAuthService _authService = authService;

    /// <summary>Registers a new account.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<RegisteredUser>>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var registeredUser = await _authService.RegisterAsync(
                request.UserName,
                request.Password,
                cancellationToken);
            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<RegisteredUser>.Success(registeredUser));
        }
        catch (DuplicateUserNameException)
        {
            return Conflict(Error("userName", "An account with that user name already exists."));
        }
    }

    /// <summary>Authenticates a user and issues a token pair.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthTokens>>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var tokens = await _authService.LoginAsync(
                request.UserName,
                request.Password,
                cancellationToken);
            return Ok(ApiResponse<AuthTokens>.Success(tokens));
        }
        catch (InvalidCredentialsException)
        {
            return Unauthorized(Error("credentials", "The user name or password is incorrect."));
        }
    }

    /// <summary>Rotates a refresh token and issues a new access token.</summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<ApiResponse<AuthTokens>>> Refresh(
        RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var tokens = await _authService.RefreshAsync(request.RefreshToken, cancellationToken);
            return Ok(ApiResponse<AuthTokens>.Success(tokens));
        }
        catch (InvalidRefreshTokenException)
        {
            return Unauthorized(Error("refreshToken", "The refresh token is invalid or expired."));
        }
    }

    /// <summary>Revokes a refresh token and signs the user out.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        LogoutRequest request,
        CancellationToken cancellationToken)
    {
        await _authService.LogoutAsync(request.RefreshToken, cancellationToken);
        return NoContent();
    }

    private static ApiResponse<object?> Error(string key, string message) =>
        ApiResponse<object?>.Failure([new ApiMessage(key, [message])]);
}
