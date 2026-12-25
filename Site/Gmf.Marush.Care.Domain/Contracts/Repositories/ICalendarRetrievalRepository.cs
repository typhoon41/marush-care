using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Domain.Contracts.Repositories;

public interface ICalendarRetrievalRepository
{
    Task<IEnumerable<CalendarEntry>> GetEntriesForWeek(DateOnly weekStart, CancellationToken cancellationToken);
    Task<bool> IsOccupied(CalendarBooking booking, CancellationToken cancellationToken);
    Task<bool> IsNonWorkingDay(DateOnly day, CancellationToken cancellationToken);
    Task<CalendarEntry?> GetEntryById(Guid id, CancellationToken cancellationToken);
    Task<IEnumerable<CalendarNote>> GetNotesForWeek(DateOnly weekStart, CancellationToken cancellationToken);
    Task<IEnumerable<CalendarAppointment>> GetPublicAppointmentsForWeek(DateOnly weekStart, CancellationToken cancellationToken);
    Task<(string Email, string Language)?> GetAppointmentContact(Guid appointmentId, CancellationToken cancellationToken);
}
