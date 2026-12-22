using System.Text.Json.Serialization;

namespace Sequis.Api.Contracts;

/// <param name="Key">The field or category the messages relate to.</param>
/// <param name="Messages">The messages for the key.</param>
public sealed record ApiMessage(string Key, IReadOnlyList<string> Messages);

/// <summary>The common response envelope returned by API endpoints.</summary>
/// <typeparam name="T">The response data type.</typeparam>
public sealed record ApiResponse<T>
{
    /// <summary>Optional response messages.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<ApiMessage>? Errors { get; init; }

    /// <summary>Optional response data.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public T? Data { get; init; }

    /// <summary>Creates a successful response with data.</summary>
    /// <param name="data">The response data.</param>
    /// <returns>The response envelope.</returns>
    public static ApiResponse<T> Success(T data) => new() { Data = data };

    /// <summary>Creates a failed response with messages.</summary>
    /// <param name="messages">The grouped error messages.</param>
    /// <returns>The response envelope.</returns>
    public static ApiResponse<T> Failure(IReadOnlyList<ApiMessage> messages) =>
        new() { Errors = messages };
}
