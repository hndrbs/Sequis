using FluentValidation;
using Sequis.Application.Dto;

namespace Sequis.Application.Validators;

public abstract class PagedQueryValidator<TQuery> : AbstractValidator<TQuery>
    where TQuery : PagedQuery
{
    protected PagedQueryValidator(PaginationOptions? options = null)
    {
        var maxPageSize = (options ?? new PaginationOptions()).MaxPageSize;

        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(query => query.Items)
            .InclusiveBetween(1, maxPageSize)
            .When(query => query.Items.HasValue);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, maxPageSize)
            .When(query => query.PageSize.HasValue);
    }
}
