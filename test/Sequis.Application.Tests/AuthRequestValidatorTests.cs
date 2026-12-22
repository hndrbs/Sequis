using Sequis.Application.Dto;
using Sequis.Application.Validators;

namespace Sequis.Application.Tests;

public sealed class AuthRequestValidatorTests
{
    [Fact]
    public async Task Register_validator_accepts_valid_request()
    {
        var result = await new RegisterRequestValidator().ValidateAsync(
            new RegisterRequest
            {
                UserName = "alice_01.test-user",
                Password = "StrongPass1"
            });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("ab", "StrongPass1", "UserName")]
    [InlineData("alice!", "StrongPass1", "UserName")]
    [InlineData("valid-user", "short1", "Password")]
    [InlineData("valid-user", "12345678", "Password")]
    [InlineData("valid-user", "Password", "Password")]
    public async Task Register_validator_rejects_invalid_fields(
        string userName,
        string password,
        string expectedProperty)
    {
        var result = await new RegisterRequestValidator().ValidateAsync(
            new RegisterRequest
            {
                UserName = userName,
                Password = password
            });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == expectedProperty);
    }

    [Fact]
    public async Task Register_validator_rejects_values_over_maximum_length()
    {
        var result = await new RegisterRequestValidator().ValidateAsync(
            new RegisterRequest
            {
                UserName = new string('a', 51),
                Password = new string('a', 129)
            });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == "UserName");
        Assert.Contains(result.Errors, error => error.PropertyName == "Password");
    }

    [Fact]
    public async Task Login_validator_requires_user_name_and_password()
    {
        var result = await new LoginRequestValidator().ValidateAsync(
            new LoginRequest
            {
                UserName = string.Empty,
                Password = string.Empty
            });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == "UserName");
        Assert.Contains(result.Errors, error => error.PropertyName == "Password");
    }

    [Fact]
    public async Task Refresh_and_logout_validators_require_refresh_token()
    {
        var refreshResult = await new RefreshTokenRequestValidator().ValidateAsync(
            new RefreshTokenRequest { RefreshToken = string.Empty });
        var logoutResult = await new LogoutRequestValidator().ValidateAsync(
            new LogoutRequest { RefreshToken = string.Empty });

        Assert.False(refreshResult.IsValid);
        Assert.False(logoutResult.IsValid);
    }
}
