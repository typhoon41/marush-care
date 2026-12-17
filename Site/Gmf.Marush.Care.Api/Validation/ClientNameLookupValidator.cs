using FluentValidation;
using Gmf.Marush.Care.Api.Models.Customers;

namespace Gmf.Marush.Care.Api.Validation;
public class ClientNameLookupValidator : AbstractValidator<ClientNameLookup>
{
    public ClientNameLookupValidator() =>
        _ = this.SetupValidationFor(lookup => lookup.FullName, true, ClientNameLookup.FullNameLength);
}
