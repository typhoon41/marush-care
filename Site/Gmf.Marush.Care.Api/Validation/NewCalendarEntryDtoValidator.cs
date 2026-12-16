using FluentValidation;
using Gmf.Marush.Care.Api.Models.Calendar;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Configurations.Appointments;

namespace Gmf.Marush.Care.Api.Validation;
public class NewCalendarEntryDtoValidator : AbstractValidator<NewCalendarEntryDto>
{
    private const int TreatmentNameLength = AppointmentTreatmentConfiguration.NameLength;
    // Notes are stored as the appointment description; must stay in sync with the client edit page limit.
    private const int NotesLength = 6000;
    private const int MaximumTreatments = TreatmentSelection.MaximumTreatments;
    private const int MaximumDurationInHours = 4;
    private static readonly TimeOnly CalendarStart = new(11, 0);
    private static readonly TimeOnly CalendarEnd = new(22, 0);

    public NewCalendarEntryDtoValidator()
    {
        _ = RuleFor(x => x.Date).NotEmpty();
        _ = RuleFor(x => x.StartTime)
            .Must(t => t >= CalendarStart && t < CalendarEnd)
            .WithMessage("Vreme početka mora biti između 11:00 i 22:00.");
        _ = RuleFor(x => x.EndTime)
            .Must(t => t > CalendarStart && t <= CalendarEnd)
            .WithMessage("Vreme kraja mora biti između 11:00 i 22:00.")
            .Must((request, end) => end > request.StartTime)
            .WithMessage("Vreme kraja mora biti posle vremena početka.")
            .Must((request, end) => (end - request.StartTime).TotalMinutes % 15 == 0)
            .WithMessage("Trajanje mora biti na 15 minuta.")
            .Must((request, end) => (end - request.StartTime).TotalHours <= MaximumDurationInHours)
            .WithMessage($"Termin ne može trajati duže od {MaximumDurationInHours} sata.");
        _ = RuleFor(x => x.StartTime)
            .Must(t => t.Minute % 15 == 0)
            .WithMessage("Vreme početka mora biti na 15 minuta.");
        _ = RuleFor(x => x.CustomerId).NotEmpty().When(x => !x.AppointmentId.HasValue && x.NewClient is null)
            .WithMessage("Izaberite klijenta iz liste ili unesite novog.");
        _ = RuleFor(x => x.NewClient).Null().When(x => x.CustomerId.HasValue)
            .WithMessage("Izaberite postojećeg klijenta ili unesite novog, ne oba.");
        _ = RuleFor(x => x.NewClient!).SetValidator(new NewCalendarClientDtoValidator());
        _ = RuleFor(x => x.Notes).MaximumLength(NotesLength);
        _ = RuleFor(x => x.Money)
            .InclusiveBetween(0, AppointmentConfiguration.MaximumMoney)
            .When(x => x.Money.HasValue)
            .WithMessage($"Iznos mora biti između 0 i {AppointmentConfiguration.MaximumMoney:N2} RSD.");
        _ = RuleForEach(x => x.Treatments).NotEmpty().MaximumLength(TreatmentNameLength)
            .WithMessage($"Naziv tretmana mora imati između 1 i {TreatmentNameLength} karaktera.");
        _ = RuleFor(x => x.Treatments)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(treatments => treatments.Count() <= MaximumTreatments)
            .WithMessage($"Najviše {MaximumTreatments} tretmana po terminu.");
    }
}
