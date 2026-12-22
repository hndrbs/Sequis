using Sequis.Application.Dto;

namespace Sequis.Application.Validators;

public sealed class GetInsuranceApplicationsQueryValidator
    : PagedQueryValidator<GetInsuranceApplicationsQuery>
{
    public GetInsuranceApplicationsQueryValidator(PaginationOptions? options = null)
        : base(options)
    {
    }
}
