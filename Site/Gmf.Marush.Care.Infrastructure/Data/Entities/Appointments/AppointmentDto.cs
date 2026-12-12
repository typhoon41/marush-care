using GMForce.NDDD.Abstractions;
using GMForce.NDDD.Persistance;
using Gmf.Marush.Care.Domain.Enumerations;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Customers;

namespace Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;

public record AppointmentDto : EntityDto
{
    public static readonly TimeSpan DefaultDuration = TimeSpan.FromHours(1);

    public Guid CustomerId { get; set; }
    public string? Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Language { get; set; } = string.Empty;
    public DateTimeOffset ScheduledFor { get; set; }
    public DateTimeOffset? ExpectedEndTime { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal? Money { get; set; }
    public bool BookedOnline { get; set; }
    public IList<AppointmentTreatmentDto> Treatments { get; } = [];
    public CustomerDto Customer { get; set; } = new CustomerDto();
    public AppointmentStatusDto Status { get; set; } = new AppointmentStatusDto();
    public CustomerPhoneDto CustomerPhone { get; set; } = new CustomerPhoneDto();
    public CustomerEmailDto? CustomerEmail { get; set; } = new CustomerEmailDto();

    public AppointmentStatus MapToStatus() => new(Status.Id, Status.Name);

    public DateTimeOffset End() => ExpectedEndTime ?? ScheduledFor.Add(DefaultDuration);

    public CalendarAppointment MapToCalendarAppointment()
    {
        var period = CalendarPeriod.Of(ScheduledFor, End());
        return new CalendarAppointment(Id, period.Date, period.StartTime, period.EndTime,
            $"{Customer.Name} {Customer.Surname}".Trim(), Phone, Email ?? string.Empty, Status.Name, Description,
            Money, TreatmentNames());
    }

    public IReadOnlyCollection<string> TreatmentNames() => [.. Treatments.Select(treatment => treatment.Name)];

    // Keeps the treatments that are still named, so their rows are not deleted and inserted again.
    public void ReplaceTreatments(IReadOnlyCollection<string> names)
    {
        foreach (var removed in Treatments.Where(existing => !names.Contains(existing.Name)).ToList())
        {
            _ = Treatments.Remove(removed);
        }

        var kept = Treatments.Select(existing => existing.Name).ToHashSet();
        foreach (var name in names.Where(name => !kept.Contains(name)).Distinct())
        {
            Treatments.Add(new AppointmentTreatmentDto { AppointmentId = Id, Appointment = this, Name = name });
        }
    }

    public void AssignCustomer(CustomerDto customer)
    {
        var phone = customer.Phones.First();
        var email = customer.Emails.FirstOrDefault();
        CustomerId = customer.Id;
        Customer = customer;
        Phone = phone.PhoneNumber ?? string.Empty;
        Email = email?.Email;
        CustomerPhone = phone;
        CustomerEmail = email;
    }

    public void Schedule(Period period)
    {
        ScheduledFor = period.StartDate;
        ExpectedEndTime = period.EndDate;
    }

    public static AppointmentDto MapFrom(CustomerDetails customer, CustomerAppointment appointment, AppointmentStatusDto status, CustomerDto entity)
    {
        var visit = new AppointmentDto
        {
            Language = "sr",
            Phone = entity.Phones.First().PhoneNumber ?? string.Empty,
            Email = entity.Emails.FirstOrDefault()?.Email ?? string.Empty,
            Description = appointment.Description,
            Customer = entity,
            Status = status,
            CustomerPhone = entity.Phones.First(),
            CustomerEmail = entity.Emails.FirstOrDefault()
        };
        visit.Schedule(SalonTimeZone.WholeDays(appointment.Date, appointment.Date));
        return visit;
    }
}
