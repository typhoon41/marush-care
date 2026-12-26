using System.Globalization;
using GMForce.NDDD.Abstractions;
using Gmf.Marush.Care.Domain.Contracts.Repositories;
using Gmf.Marush.Care.Domain.Enumerations;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Customers;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Infrastructure.Data.Repositories;

public class AppointmentRepository(DbContext context) : IAppointmentRepository
{
    private readonly DbSet<AppointmentDto> _appointments = context.Set<AppointmentDto>();
    private readonly DbContext _context = context ?? throw new ArgumentNullException(nameof(context));

    public async Task<(string Email, string Language, DateTimeOffset Start)?> Make(AppointmentDecision decision)
    {
        var newStatus = GetStatus(decision.NewStatus);
        var appointment = await _appointments
            .Include(stored => stored.Status)
            .SingleOrDefaultAsync(stored => stored.Id == decision.AppointmentId);

        if (appointment is null || AppointmentDecision.MadeOnOutdated(appointment.Status.Id))
        {
            return null;
        }

        appointment.Status = newStatus;
        return (appointment.Email ?? string.Empty, appointment.Language ?? string.Empty, appointment.ScheduledFor);
    }

    public async Task<Guid> ScheduleNew(Customer customer, Period appointment, TreatmentSelection treatments, CancellationToken cancellationToken)
    {
        var statusRequested = GetStatus();
        var newCustomer = new CustomerDto
        {
            Name = customer.Name,
            Surname = customer.Surname
        };

        return await Create(customer, appointment, treatments, statusRequested, newCustomer, null, null, cancellationToken);
    }

    public async Task<Guid> ScheduleExisting(ExistingCustomer customer, Period appointment, TreatmentSelection treatments,
        CancellationToken cancellationToken)
    {
        var statusRequested = GetStatus();
        // FindCustomerBy loaded the matched client into this context, with its emails and phones.
        var oldCustomerEntity = GetFetchedEntity<CustomerDto>(stored => stored.Id == customer.Id)
            ?? throw new InvalidOperationException($"Client {customer.Id} was matched but is not loaded.");
        var previouslyUsedEmail = oldCustomerEntity.Emails.FirstOrDefault(email => email.Email == customer.Email)
            ?? GetFetchedEntity<CustomerEmailDto>(email => email.CustomerId == customer.Id && email.Email == customer.Email);
        var previouslyUsedPhone = oldCustomerEntity.Phones.FirstOrDefault(phone => phone.PhoneNumber == customer.Phone)
            ?? GetFetchedEntity<CustomerPhoneDto>(phone => phone.CustomerId == customer.Id && phone.PhoneNumber == customer.Phone);

        return await Create(customer, appointment, treatments, statusRequested, oldCustomerEntity, previouslyUsedEmail, previouslyUsedPhone,
            cancellationToken);
    }

    private async Task<Guid> Create(Customer customer, Period appointment, TreatmentSelection treatments,
        AppointmentStatusDto statusRequested, CustomerDto newCustomer,
        CustomerEmailDto? previouslyUsedEmail, CustomerPhoneDto? previouslyUsedPhone, CancellationToken cancellationToken)
    {
        var newAppointment = new AppointmentDto
        {
            Language = CultureInfo.CurrentCulture.TwoLetterISOLanguageName,
            ScheduledFor = appointment.StartDate,
            ExpectedEndTime = appointment.EndDate,
            Customer = newCustomer,
            CustomerPhone = previouslyUsedPhone ?? new CustomerPhoneDto
            {
                Customer = newCustomer,
                PhoneNumber = customer.Phone
            },
            CustomerEmail = previouslyUsedEmail ?? new CustomerEmailDto()
            {
                Customer = newCustomer,
                Email = customer.Email
            },
            Status = statusRequested,
            Money = treatments.Money,
            BookedOnline = true
        };
        newAppointment.ReplaceTreatments(treatments.Treatments);

        _ = await _appointments.AddAsync(newAppointment, cancellationToken);
        return newAppointment.Id;
    }

    public void DetachAll()
    {
        foreach (var entry in _context.ChangeTracker.Entries())
        {
            entry.State = EntityState.Detached;
        }
    }

    private AppointmentStatusDto GetStatus(Guid? statusId = null)
    {
        var statusRequested = new AppointmentStatusDto { Id = statusId ?? AppointmentStatus.Requested.Value };
        _ = _context.Set<AppointmentStatusDto>().Attach(statusRequested);
        return statusRequested;
    }

    private T? GetFetchedEntity<T>(Func<T, bool> expression) =>
        _context.ChangeTracker.Entries()
                .Select(entry => entry.Entity)
                .OfType<T>()
                .SingleOrDefault(expression);
}
