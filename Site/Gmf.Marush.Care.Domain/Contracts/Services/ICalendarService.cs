using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Domain.Contracts.Services;

public interface ICalendarService
{
    Task<CalendarWeek> GetWeek(DateOnly weekStart, CancellationToken cancellationToken);
    Task<bool> CreateEntry(CalendarEntry entry, NewClient? newClient, Guid userId, CancellationToken cancellationToken);
    Task<bool> UpdateEntry(Guid id, CalendarEntry entry, NewClient? newClient, Guid userId, CancellationToken cancellationToken);
    Task<bool> DeleteEntry(Guid id, CancellationToken cancellationToken);
    Task UpsertNote(CalendarNote note, CancellationToken cancellationToken);
    Task<bool> DeleteNote(Guid id, CancellationToken cancellationToken);
}
