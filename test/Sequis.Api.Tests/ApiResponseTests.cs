using System;
using System.Text.Json;

namespace Sequis.Api.Tests;

public sealed class ApiResponseTests
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    [Fact]
    public void Success_serializes_data_and_omits_errors()
    {
        var response = ApiResponse<AuthTokens>.Success(
            new AuthTokens(
                Guid.NewGuid(),
                "alice",
                "access-token",
                DateTimeOffset.UtcNow.AddMinutes(5),
                "refresh-token",
                DateTimeOffset.UtcNow.AddDays(7)));

        using var document = JsonDocument.Parse(
            JsonSerializer.Serialize(response, JsonOptions));

        Assert.False(document.RootElement.TryGetProperty("errors", out _));
        Assert.Equal(
            "alice",
            document.RootElement.GetProperty("data").GetProperty("userName").GetString());
    }

    [Fact]
    public void Failure_serializes_grouped_errors_and_omits_data()
    {
        var response = ApiResponse<object?>.Failure(
            [new ApiMessage("userName", ["Name is required."])]);

        using var document = JsonDocument.Parse(
            JsonSerializer.Serialize(response, JsonOptions));

        Assert.False(document.RootElement.TryGetProperty("data", out _));
        var message = document.RootElement.GetProperty("errors")[0];
        Assert.Equal("userName", message.GetProperty("key").GetString());
        Assert.Equal(
            "Name is required.",
            message.GetProperty("messages")[0].GetString());
    }
}
