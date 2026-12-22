using System.Text.Json.Serialization;
using Sequis.Application.Dto;

namespace Sequis.Api.Contracts;

/// <summary>The common response envelope returned by API endpoints.</summary>
/// <typeparam name="T">The response data type.</typeparam>
public sealed record ApiResponse<T>
{
    /// <summary>Optional response data.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public T? Data { get; init; }

    /// <summary>Optional pagination metadata.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Pagination? Pagination { get; init; }

    /// <summary>Creates a successful response with data.</summary>
    /// <param name="data">The response data.</param>
    /// <returns>The response envelope.</returns>
    public static ApiResponse<T> Success(T data) => new() { Data = data };

    /// <summary>Creates a successful response with data and pagination metadata.</summary>
    /// <param name="data">The response data.</param>
    /// <param name="pagination">The pagination metadata.</param>
    /// <returns>The response envelope.</returns>
    public static ApiResponse<T> Success(T data, Pagination pagination) =>
        new() { Data = data, Pagination = pagination };
}
