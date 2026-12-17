using System.Linq.Expressions;
using FluentValidation;
using GMForce.NDDD.Abstractions;
using Gmf.Marush.Care.Api.Models.Customers;
using Gmf.Marush.Care.Api.Resources;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Configurations.Customers;

namespace Gmf.Marush.Care.Api.Validation;

public static class ValidatorExtensions
{
    public static IRuleBuilderOptions<T, string> SetupValidationFor<T>(this AbstractValidator<T> validator,
        Expression<Func<T, string>> property, bool required = true, int? length = null)
    {
        var lengthToSet = length ?? CustomerConfiguration.DefaultLength;
        var rule = validator.RuleFor(property);

        if (required)
        {
            rule.NotEmpty()
            .WithMessage(Labels.ValidationRequired);
        }

        return rule.MaximumLength(lengthToSet)
                .WithMessage(Labels.ValidationLength);
    }

    public static IRuleBuilderOptions<T, string> MustBePhoneNumber<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .WithMessage(Labels.ValidationRequired)
            .MaximumLength(PhonesConfiguration.PhoneLength)
            .WithMessage(Labels.ValidationLength)
            .Matches(Customer.PhoneRegex)
            .WithMessage(Labels.ValidationPhone);

    public static void SetupCustomerRules<T>(this AbstractValidator<T> validator) where T : NewCustomerDto
    {
        _ = validator.SetupValidationFor(request => request.Name);
        _ = validator.SetupValidationFor(request => request.Surname);

        // A client created on the calendar gives only a phone, so emails may be empty.
        _ = validator.RuleFor(request => request.Emails)
            .NotNull()
            .WithMessage(Labels.ValidationRequired);

        _ = validator.RuleForEach(request => request.Emails)
            .NotEmpty()
            .WithMessage(Labels.ValidationRequired)
            .EmailAddress()
            .WithMessage(Labels.ValidationEmail)
            .MaximumLength(EmailsConfiguration.DefaultLength)
            .WithMessage(Labels.ValidationLength);

        _ = validator.RuleFor(request => request.Phones)
            .NotNull()
            .WithMessage(Labels.ValidationRequired)
            .Must(phones => phones.Any())
            .WithMessage(Labels.ValidationRequired);

        _ = validator.RuleForEach(request => request.Phones).MustBePhoneNumber();

        _ = validator.RuleForEach(request => request.Appointments)
            .NotNull()
            .WithMessage(Labels.ValidationRequired)
            .ChildRules(appointment => appointment.RuleFor(visit => visit.Description)
                    .NotEmpty()
                    .WithMessage(Labels.ValidationRequired));

        _ = validator.RuleFor(request => request.Birthday)
            .Must((request, date) => new Period(DateTime.UtcNow.AddYears(-100), DateTime.UtcNow).Contains(date?.ToDateTime(new TimeOnly(0)) ?? DateTime.UtcNow.AddYears(-50)))
            .WithMessage(Labels.ValidationInterval);

        _ = validator.SetupValidationFor(request => request.City!, false);
        _ = validator.SetupValidationFor(request => request.Diagnosis!, false, CustomerPropertiesConfiguration.IssuesLength);
        _ = validator.SetupValidationFor(request => request.Allergies!, false, CustomerPropertiesConfiguration.IssuesLength);
        _ = validator.SetupValidationFor(request => request.Comments!, false, CustomerPropertiesConfiguration.AttachmentsLength);
        _ = validator.SetupValidationFor(request => request.Remarks!, false, CustomerPropertiesConfiguration.AttachmentsLength);
    }
}
