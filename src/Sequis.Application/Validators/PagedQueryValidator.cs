using FluentValidation;
using Sequis.Application.Dto;

namespace Sequis.Application.Validators;

public abstract class PagedQueryValidator<TQuery> : AbstractValidator<TQuery>
    where TQuery : PagedQuery
{
    protected PagedQueryValidator()
    {
        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, PagedQuery.MaxPageSize)
            .When(query => query.PageSize.HasValue);
    }
}
