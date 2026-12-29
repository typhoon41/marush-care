using Gmf.Marush.Care.Domain.Contracts.Repositories;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Calendar;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Infrastructure.Data.Repositories;

public class CalendarModificationRepository(DbContext context) : ICalendarModificationRepository
{
    private readonly DbSet<CalendarEntryDto> _entries = context.Set<CalendarEntryDto>();
    private readonly DbSet<CalendarNoteDto> _notes = context.Set<CalendarNoteDto>();
    private readonly CalendarEntryAppointments _appointments = new(context);

    // False when the online request or the customer the entry is for does not exist; nothing is changed then.
    public async Task<bool> AddEntry(CalendarEntry entry, CancellationToken cancellationToken)
    {
        var appointment = await _appointments.For(entry, cancellationToken);
        if (appointment is null)
        {
            return false;
        }

        appointment.Schedule(entry.Period);
        if (!string.IsNullOrWhiteSpace(entry.Notes))
        {
            appointment.Description = entry.Notes;
        }

        appointment.Money = entry.Money;
        appointment.ReplaceTreatments(entry.Treatments);

        var dto = new CalendarEntryDto
        {
            AppointmentId = appointment.Id,
            Appointment = appointment
        };

        _ = await _entries.AddAsync(dto, cancellationToken);
        return true;
    }

    // False when the entry or its new customer does not exist; nothing is changed then.
    public async Task<bool> UpdateEntry(Guid id, CalendarEntry entry, CancellationToken cancellationToken)
    {
        var dto = await _entries
            .Include(existing => existing.Appointment.Treatments)
            .SingleOrDefaultAsync(existing => existing.Id == id, cancellationToken);
        if (dto is null || !await _appointments.Reassign(dto.Appointment, entry.CustomerId, cancellationToken))
        {
            return false;
        }

        dto.Appointment.Schedule(entry.Period);
        dto.Appointment.Description = entry.Notes ?? string.Empty;
        dto.Appointment.Money = entry.Money;
        dto.Appointment.ReplaceTreatments(entry.Treatments);
        return true;
    }

    public async Task<bool> DeleteEntry(Guid id, CancellationToken cancellationToken)
    {
        var dto = await _entries
            .Include(entry => entry.Appointment)
            .SingleOrDefaultAsync(entry => entry.Id == id, cancellationToken);
        if (dto is null)
        {
            return false;
        }

        _ = _entries.Remove(dto);
        _appointments.Remove(dto.Appointment);
        return true;
    }

    public async Task UpsertNote(CalendarNote note, CancellationToken cancellationToken)
    {
        var existing = await _notes
            .SingleOrDefaultAsync(dto => dto.Date == note.Date && dto.NoteType == note.Type.Value, cancellationToken);
        if (existing is null)
        {
            _ = await _notes.AddAsync(CalendarNoteDto.FromDomain(note), cancellationToken);
            return;
        }

        existing.Content = note.Content;
    }

    public async Task<bool> DeleteNote(Guid id, CancellationToken cancellationToken)
    {
        var dto = await _notes.FindAsync([id], cancellationToken);
        if (dto is null)
        {
            return false;
        }

        _ = _notes.Remove(dto);
        return true;
    }
}
