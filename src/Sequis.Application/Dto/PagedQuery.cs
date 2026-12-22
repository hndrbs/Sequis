namespace Sequis.Application.Dto;

public class PagedQuery
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    public int Page { get; set; } = DefaultPage;
    public int? PageSize { get; set; }

    public int GetPageSize() => PageSize ?? DefaultPageSize;
}