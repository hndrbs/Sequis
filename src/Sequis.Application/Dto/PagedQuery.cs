namespace Sequis.Application.Dto;

public class PagedQuery
{
    public const int DefaultPage = 1;

    public int Page { get; set; } = DefaultPage;
    public int? PageSize { get; set; }

    public int GetPageSize(int defaultPageSize) => PageSize ?? defaultPageSize;
}