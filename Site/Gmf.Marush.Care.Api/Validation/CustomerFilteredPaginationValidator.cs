using FluentValidation;
using Gmf.Marush.Care.Api.Models.Customers;

namespace Gmf.Marush.Care.Api.Validation;

public class CustomerFilteredPaginationValidator : AbstractValidator<CustomerFilteredPagination>
{
    public CustomerFilteredPaginationValidator()
    {
        _ = RuleFor(request => request.PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Broj stranice mora biti najmanje 1.");
        _ = RuleFor(request => request.PageSize)
            .InclusiveBetween(1, CustomerFilteredPagination.MaximumPageSize)
            .WithMessage($"Veličina stranice mora biti između 1 i {CustomerFilteredPagination.MaximumPageSize}.");
    }
}
