namespace Sequis.Application.Dto;

public sealed record PaginationOptions
{
    public const int DefaultSize = 10;
    public const int MaxSize = 100;

    public int DefaultPageSize { get; init; } = DefaultSize;
    public int MaxPageSize { get; init; } = MaxSize;
}
