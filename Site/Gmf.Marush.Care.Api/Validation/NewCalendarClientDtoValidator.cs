using FluentValidation;
using Gmf.Marush.Care.Api.Models.Calendar;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Configurations.Customers;

namespace Gmf.Marush.Care.Api.Validation;
public class NewCalendarClientDtoValidator : AbstractValidator<NewCalendarClientDto>
{
    private const int NameLength = CustomerConfiguration.DefaultLength;

    public NewCalendarClientDtoValidator()
    {
        _ = RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Ime je obavezno.")
            .MaximumLength(NameLength).WithMessage($"Ime može imati najviše {NameLength} karaktera.");
        _ = RuleFor(x => x.Surname)
            .NotEmpty().WithMessage("Prezime je obavezno.")
            .MaximumLength(NameLength).WithMessage($"Prezime može imati najviše {NameLength} karaktera.");
        _ = RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Telefon je obavezan.")
            .Matches(Customer.PhoneRegex).WithMessage("Telefon mora biti u formatu 06XXXXXXXX ili +XXXXXXXXXXXX.");
    }
}
