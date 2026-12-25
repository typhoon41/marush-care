using Gmf.Marush.Care.Domain.Contracts.Repositories;
using Gmf.Marush.Care.Domain.Enumerations;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Customers;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Infrastructure.Data.Repositories;

public class CustomerModificationRepository(DbContext context, TimeProvider clock) : ICustomerModificationRepository
{
    private readonly DbSet<CustomerDto> _customers = context.Set<CustomerDto>();

    public async Task<bool> Delete(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _customers.FindAsync([id], cancellationToken);
        if (entity is null)
        {
            return false;
        }

        _ = _customers.Remove(entity);
        return true;
    }

    public async Task Store(CustomerDetails customer, Guid userId, CancellationToken cancellationToken)
    {
        if (customer.Id is null)
        {
            _ = await Add(customer, userId, cancellationToken);
        }

        else
        {
            await Update(customer, customer.Id.Value, Attach(userId), cancellationToken);
        }
    }

    public async Task<Guid> Add(CustomerDetails customer, Guid userId, CancellationToken cancellationToken)
    {
        var entity = CustomerDto.MapFrom(new CustomerDto(), customer, Attach(userId), clock.GetUtcNow());
        SetContactDetailsFor(customer, entity);
        AddAppointmentsFor(customer, entity);

        _ = await _customers.AddAsync(entity, cancellationToken);
        return entity.Id;
    }

    private UserDto Attach(Guid userId) =>
        context.Set<UserDto>().Local.SingleOrDefault(user => user.Id == userId)
        ?? context.Set<UserDto>().Attach(new UserDto { Id = userId }).Entity;

    private void AddAppointmentsFor(CustomerDetails customer, CustomerDto entity)
    {
        var status = new AppointmentStatusDto { Id = AppointmentStatus.Performed.Value };
        context.Set<AppointmentStatusDto>().Attach(status);
        foreach (var appointment in customer.Appointments)
        {
            entity.Appointments.Add(AppointmentDto.MapFrom(customer, appointment, status, entity));
        }
    }

    private async Task Update(CustomerDetails customer, Guid id, UserDto user, CancellationToken cancellationToken)
    {
        var entity = await context.Set<CustomerDto>()
            .Include(stored => stored.Phones)
            .Include(stored => stored.Emails)
            .Include(stored => stored.Properties)
            .Include(stored => stored.Appointments)
            .ThenInclude(appointment => appointment.CustomerEmail)
            .Include(stored => stored.Appointments)
            .ThenInclude(appointment => appointment.CustomerPhone)
            .Include(stored => stored.Appointments)
            .ThenInclude(appointment => appointment.Status)
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new InvalidOperationException($"Customer with id {id} not found for update.");

        _ = CustomerDto.MapFrom(entity, customer, user, clock.GetUtcNow());

        SetContactDetailsFor(customer, entity);
        SetAppointmentsFor(customer, entity);
    }

    private void SetAppointmentsFor(CustomerDetails customer, CustomerDto entity)
    {
        var incomingDates = customer.Appointments.Select(appointment => appointment.Date).ToHashSet();
        var existingByDate = entity.Appointments
            .Where(appointment => appointment.MapToStatus().IsExecuted())
            .ToDictionary(appointment => SalonTimeZone.DayOf(appointment.ScheduledFor), appointment => appointment);

        var toRemove = entity.Appointments
            .Where(appointment => !incomingDates.Contains(SalonTimeZone.DayOf(appointment.ScheduledFor)))
            .ToList();

        foreach (var remove in toRemove)
        {
            entity.Appointments.Remove(remove);
        }

        var newStatus = new AppointmentStatusDto { Id = AppointmentStatus.Performed.Value };
        var statusId = newStatus.Id;
        var statusSet = context.Set<AppointmentStatusDto>();

        var status = statusSet.Local.FirstOrDefault(tracked => tracked.Id == statusId)
            ?? entity.Appointments.Select(appointment => appointment.Status).FirstOrDefault(loaded => loaded.Id == statusId)
            ?? statusSet.Attach(newStatus).Entity;

        foreach (var incoming in customer.Appointments)
        {
            if (existingByDate.TryGetValue(incoming.Date, out var existing))
            {
                existing.Description = incoming.Description;
            }
            else
            {
                var newAppointment = AppointmentDto.MapFrom(customer, incoming, status, entity);
                entity.Appointments.Add(newAppointment);
            }
        }
    }

    private void SetContactDetailsFor(CustomerDetails customer, CustomerDto entity)
    {
        var incomingPhones = customer.Phones.ToHashSet(StringComparer.Ordinal);
        var incomingEmails = customer.Emails.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var phonesToRemove = entity.Phones.Where(stored => !incomingPhones.Contains(stored.PhoneNumber)).ToList();

        var remainingPhoneNumber =
            entity.Phones.Where(stored => incomingPhones.Contains(stored.PhoneNumber)).Select(stored => stored.PhoneNumber).FirstOrDefault()
            ?? incomingPhones.First();
        var phoneNumbersToRemove = phonesToRemove.Select(removed => removed.PhoneNumber).ToHashSet();

        foreach (var appointment in entity.Appointments)
        {
            if (phoneNumbersToRemove.Contains(appointment.Phone))
            {
                appointment.Phone = remainingPhoneNumber;
            }
        }

        foreach (var remove in phonesToRemove)
        {
            entity.Phones.Remove(remove);
            context.Remove(remove);
        }

        var emailsToRemove = entity.Emails.Where(stored => !incomingEmails.Contains(stored.Email)).ToList();
        var remainingEmail = entity.Emails.FirstOrDefault(stored => incomingEmails.Contains(stored.Email));
        var emailsRemoved = emailsToRemove.Select(removed => removed.Email).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // A visit keeps a remaining email, or none once the client has no email left.
        foreach (var appointment in entity.Appointments.Where(visit => visit.Email is not null && emailsRemoved.Contains(visit.Email)))
        {
            appointment.Email = remainingEmail?.Email;
            appointment.CustomerEmail = remainingEmail;
        }

        foreach (var remove in emailsToRemove)
        {
            entity.Emails.Remove(remove);
            context.Remove(remove);
        }

        foreach (var phone in incomingPhones)
        {
            if (entity.Phones.Any(stored => stored.PhoneNumber == phone))
            {
                continue;
            }

            var newPhone = new CustomerPhoneDto { PhoneNumber = phone, Customer = entity };
            entity.Phones.Add(newPhone);
            context.Add(newPhone);
        }

        foreach (var email in incomingEmails)
        {
            if (entity.Emails.Any(stored => string.Equals(stored.Email, email, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var newEmail = new CustomerEmailDto { Email = email, Customer = entity };
            entity.Emails.Add(newEmail);
            context.Add(newEmail);
        }
    }
}
