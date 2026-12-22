namespace Sequis.Application.Dto;


public class PagedQuery
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 10;

    public const string SortCreatedAtAscending = "createdAt asc";
    public const string SortCreatedAtDescending = "createdAt desc";

    public int Page { get; set; } = DefaultPage;
    public int? Items { get; set; }
    public int? PageSize { get; set; }

    public int GetPageSize() => Items ?? PageSize ?? DefaultPageSize;
}