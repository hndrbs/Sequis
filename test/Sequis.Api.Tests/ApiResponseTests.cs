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
    public void Success_with_pagination_serializes_data_and_pagination()
    {
        var pagination = new Pagination(2, 5, 12, 3, "Submitted", "createdAt asc");
        var response = ApiResponse<IReadOnlyList<InsuranceApplicationDto>>.Success(
            [],
            pagination);

        using var document = JsonDocument.Parse(
            JsonSerializer.Serialize(response, JsonOptions));

        Assert.Empty(document.RootElement.GetProperty("data").EnumerateArray());
        var body = document.RootElement.GetProperty("pagination");
        Assert.Equal(2, body.GetProperty("page").GetInt32());
        Assert.Equal(5, body.GetProperty("pageSize").GetInt32());
        Assert.Equal(12, body.GetProperty("totalItems").GetInt32());
        Assert.Equal(3, body.GetProperty("totalPages").GetInt32());
        Assert.Equal("Submitted", body.GetProperty("status").GetString());
        Assert.Equal("createdAt asc", body.GetProperty("sort").GetString());
    }
}
