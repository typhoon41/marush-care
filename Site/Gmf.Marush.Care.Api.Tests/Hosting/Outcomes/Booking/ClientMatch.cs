using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Booking;

/// <summary>Which client records two online requests ended up on: how many appointments, how many clients, and their stored names.</summary>
public sealed record ClientMatch(int Appointments, int Clients, IReadOnlyList<string> Names)
{
    public static ClientMatch From(IReadOnlyCollection<AppointmentDto> appointments)
    {
        ArgumentNullException.ThrowIfNull(appointments);
        return new(appointments.Count, appointments.Select(appointment => appointment.CustomerId).Distinct().Count(),
            [.. appointments.Select(appointment => appointment.Customer.Name).Order(StringComparer.Ordinal)]);
    }

    public static ClientMatch OneClient(string name) => new(2, 1, [name, name]);

    public static ClientMatch TwoClients(string name) => new(2, 2, [name, name]);
}
