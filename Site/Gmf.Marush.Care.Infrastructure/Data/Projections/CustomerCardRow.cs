using System.Linq.Expressions;
using Gmf.Marush.Care.Domain.Enumerations;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Customers;

namespace Gmf.Marush.Care.Infrastructure.Data.Projections;

/// <summary>The stored columns of a client card, with only the visits that took place or are approved.</summary>
internal sealed record CustomerCardRow(Guid Id, string Name, string Surname, List<string> Phones, List<string> Emails,
    CustomerPropertiesDto? Properties, List<VisitRow> Visits)
{
    public static Expression<Func<CustomerDto, CustomerCardRow>> Projection { get; } = customer => new CustomerCardRow(
        customer.Id, customer.Name, customer.Surname,
        customer.Phones.Select(phone => phone.PhoneNumber).ToList(),
        customer.Emails.Select(email => email.Email).ToList(),
        customer.Properties,
        customer.Appointments
            .Where(appointment => AppointmentStatus.ExecutedValues.Contains(appointment.Status.Id))
            .Select(appointment => new VisitRow(appointment.ScheduledFor, appointment.Description))
            .ToList());

    public CustomerDetails ToDomain() => new(Id, Name, Surname,
        Phones.OrderBy(phone => phone, StringComparer.CurrentCulture),
        Emails.OrderBy(email => email, StringComparer.CurrentCulture),
        Properties?.DateOfBirth, Properties?.PlaceOfResidence, Properties?.Diagnosis, Properties?.Allergies, Properties?.Comments, Properties?.Notes,
        [.. Visits.Select(visit => visit.ToDomain()).OrderByDescending(visit => visit.Date)]);
}
