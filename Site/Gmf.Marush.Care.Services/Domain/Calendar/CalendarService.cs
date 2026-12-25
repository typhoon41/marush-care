using GMForce.NDDD.Contracts;
using Gmf.Marush.Care.Domain.Contracts.Repositories;
using Gmf.Marush.Care.Domain.Contracts.Services;
using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Services.Domain.Calendar;

public class CalendarService(ICalendarRetrievalRepository retrievalRepository,
    ICalendarModificationRepository modificationRepository,
    ICustomerModificationRepository customerRepository,
    IStoreEvents integrationEvents) : ICalendarService
{
    public async Task<CalendarWeek> GetWeek(DateOnly weekStart, CancellationToken cancellationToken)
    {
        var monday = CalendarWeek.MondayOf(weekStart);
        return new CalendarWeek(monday,
            await retrievalRepository.GetEntriesForWeek(monday, cancellationToken),
            await retrievalRepository.GetPublicAppointmentsForWeek(monday, cancellationToken),
            await retrievalRepository.GetNotesForWeek(monday, cancellationToken));
    }

    public async Task<bool> CreateEntry(CalendarEntry entry, NewClient? newClient, Guid userId, CancellationToken cancellationToken)
    {
        await Claim(new CalendarBooking(entry), cancellationToken);
        return await modificationRepository.AddEntry(await BookedFor(entry, newClient, userId, cancellationToken), cancellationToken);
    }

    public async Task<bool> UpdateEntry(Guid id, CalendarEntry entry, NewClient? newClient, Guid userId, CancellationToken cancellationToken)
    {
        var existing = await retrievalRepository.GetEntryById(id, cancellationToken);
        if (existing is null)
        {
            return false;
        }

        var booking = new CalendarBooking(entry, existing);
        await Claim(booking, cancellationToken);
        if (!await modificationRepository.UpdateEntry(id, await BookedFor(entry, newClient, userId, cancellationToken), cancellationToken))
        {
            return false;
        }

        await AnnounceRescheduling(booking, cancellationToken);
        return true;
    }

    public async Task<bool> DeleteEntry(Guid id, CancellationToken cancellationToken) =>
        await modificationRepository.DeleteEntry(id, cancellationToken);

    public async Task UpsertNote(CalendarNote note, CancellationToken cancellationToken) =>
        await modificationRepository.UpsertNote(note, cancellationToken);

    public async Task<bool> DeleteNote(Guid id, CancellationToken cancellationToken) =>
        await modificationRepository.DeleteNote(id, cancellationToken);

    // A first-time client is added only once the slot is claimed, in the same transaction as the entry.
    private async Task<CalendarEntry> BookedFor(CalendarEntry entry, NewClient? newClient, Guid userId, CancellationToken cancellationToken) =>
        newClient is null ? entry : entry.ForCustomer(await customerRepository.Add(newClient.ToDetails(), userId, cancellationToken));

    // The day and the slot are looked up only for a booking that claims one.
    private async Task Claim(CalendarBooking booking, CancellationToken cancellationToken) =>
        booking.Claim(booking.ClaimsSlot && await retrievalRepository.IsNonWorkingDay(booking.Period.Date, cancellationToken),
            booking.ClaimsSlot && await retrievalRepository.IsOccupied(booking, cancellationToken));

    private async Task AnnounceRescheduling(CalendarBooking booking, CancellationToken cancellationToken)
    {
        if (booking.MovedAppointmentId is not { } appointmentId)
        {
            return;
        }

        var contact = await retrievalRepository.GetAppointmentContact(appointmentId, cancellationToken);
        if (contact is null)
        {
            return;
        }

        integrationEvents.Add(booking.Rescheduled(contact.Value.Email, contact.Value.Language));
    }
}
