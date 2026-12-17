using FluentValidation;
using Gmf.Marush.Care.Api.Models.Calendar;

namespace Gmf.Marush.Care.Api.Validation;

public class NewCalendarClientDtoValidator : AbstractValidator<NewCalendarClientDto>
{
    public NewCalendarClientDtoValidator()
    {
        _ = this.SetupValidationFor(client => client.Name);
        _ = this.SetupValidationFor(client => client.Surname);
        _ = RuleFor(client => client.Phone).MustBePhoneNumber();
    }
}
