using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Domain.Contracts.Repositories;

public interface ICalendarModificationRepository
{
    Task<bool> AddEntry(CalendarEntry entry, CancellationToken cancellationToken);
    Task<bool> UpdateEntry(Guid id, CalendarEntry entry, CancellationToken cancellationToken);
    Task<bool> DeleteEntry(Guid id, CancellationToken cancellationToken);
    Task UpsertNote(CalendarNote note, CancellationToken cancellationToken);
    Task<bool> DeleteNote(Guid id, CancellationToken cancellationToken);
}
