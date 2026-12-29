using Gmf.Marush.Care.Domain.Enumerations;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Customers;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Infrastructure.Data.Repositories;

/// <summary>The appointment behind a calendar entry: which one it is, and whose it is.</summary>
public class CalendarEntryAppointments(DbContext context)
{
    private readonly DbSet<AppointmentDto> _appointments = context.Set<AppointmentDto>();

    /// <summary>
    /// The online request the entry is created from, moved to the client chosen for the entry if one was,
    /// or a new approved appointment for its customer. Null when that request or customer does not exist.
    /// A request comes with the treatments it was booked for, so replacing them keeps the ones still chosen.
    /// </summary>
    public async Task<AppointmentDto?> For(CalendarEntry entry, CancellationToken cancellationToken)
    {
        if (entry.AppointmentId is not { } requestId)
        {
            return await CreateFor(entry.CustomerId, cancellationToken);
        }

        var request = await _appointments
            .Include(appointment => appointment.Treatments)
            .SingleOrDefaultAsync(appointment => appointment.Id == requestId, cancellationToken);
        return request is not null && await Reassign(request, entry.CustomerId, cancellationToken) ? request : null;
    }

    /// <summary>False when the customer does not exist; the appointment is left as it was.</summary>
    public async Task<bool> Reassign(AppointmentDto appointment, Guid customerId, CancellationToken cancellationToken)
    {
        if (customerId == Guid.Empty || customerId == appointment.CustomerId)
        {
            return true;
        }

        var customer = await FindCustomer(customerId, cancellationToken);
        if (customer is null)
        {
            return false;
        }

        appointment.AssignCustomer(customer);
        return true;
    }

    public void Remove(AppointmentDto appointment) => _ = _appointments.Remove(appointment);

    private async Task<AppointmentDto?> CreateFor(Guid customerId, CancellationToken cancellationToken)
    {
        var customer = await FindCustomer(customerId, cancellationToken);
        if (customer is null)
        {
            return null;
        }

        var approvedStatus = await context.Set<AppointmentStatusDto>().FindAsync([AppointmentStatus.Approved.Value], cancellationToken)
            ?? throw new InvalidOperationException("Appointment status not found.");

        var appointment = new AppointmentDto
        {
            Language = "sr",
            Description = string.Empty,
            Status = approvedStatus
        };
        appointment.AssignCustomer(customer);
        _ = await _appointments.AddAsync(appointment, cancellationToken);
        return appointment;
    }

    // A client created together with the entry is not saved yet, so it is found among the tracked ones first.
    private async Task<CustomerDto?> FindCustomer(Guid customerId, CancellationToken cancellationToken) =>
        context.Set<CustomerDto>().Local.SingleOrDefault(customer => customer.Id == customerId
            && context.Entry(customer).State == EntityState.Added)
        ?? await context.Set<CustomerDto>()
            .Include(customer => customer.Phones)
            .Include(customer => customer.Emails)
            .SingleOrDefaultAsync(customer => customer.Id == customerId, cancellationToken);
}
