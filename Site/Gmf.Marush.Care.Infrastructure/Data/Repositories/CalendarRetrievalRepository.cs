using Gmf.Marush.Care.Domain.Contracts.Repositories;
using Gmf.Marush.Care.Domain.Enumerations;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Calendar;
using Gmf.Marush.Care.Infrastructure.Data.Projections;
using Microsoft.EntityFrameworkCore;

namespace Gmf.Marush.Care.Infrastructure.Data.Repositories;

public class CalendarRetrievalRepository(DbContext context) : ICalendarRetrievalRepository
{
    private static readonly Guid[] StatusesVisibleInCalendar =
        [AppointmentStatus.Requested.Value, AppointmentStatus.Approved.Value];

    private readonly DbSet<CalendarEntryDto> _entries = context.Set<CalendarEntryDto>();
    private readonly DbSet<CalendarNoteDto> _notes = context.Set<CalendarNoteDto>();

    public async Task<IEnumerable<CalendarEntry>> GetEntriesForWeek(DateOnly weekStart, CancellationToken cancellationToken)
    {
        var week = CalendarWeekRange.For(weekStart);
        var rows = await _entries
            .Where(entry => entry.Appointment.ScheduledFor >= week.StartDate && entry.Appointment.ScheduledFor <= week.EndDate)
            .OrderBy(entry => entry.Appointment.ScheduledFor)
            .Select(CalendarEntryRow.Projection)
            .ToListAsync(cancellationToken);
        return rows.Select(row => row.ToDomain());
    }

    // Occupied by anything the calendar draws: an entry, or an online request that has no entry yet.
    // Back-to-back periods do not count, and neither does the appointment the caller is saving.
    public async Task<bool> IsOccupied(CalendarBooking booking, CancellationToken cancellationToken)
    {
        var period = booking.Period;
        var defaultHours = AppointmentDto.DefaultDuration.TotalHours;
        return await context.Set<AppointmentDto>()
            .AsNoTracking()
            .Where(appointment => appointment.Id != booking.HeldAppointmentId)
            .Select(appointment => new
            {
                appointment.ScheduledFor,
                End = appointment.ExpectedEndTime ?? appointment.ScheduledFor.AddHours(defaultHours),
                HasEntry = _entries.Any(entry => entry.AppointmentId == appointment.Id),
                IsVisibleRequest = StatusesVisibleInCalendar.Contains(appointment.Status.Id)
            })
            .AnyAsync(taken => (taken.HasEntry || taken.IsVisibleRequest)
                               && taken.ScheduledFor < period.EndDate && taken.End > period.StartDate, cancellationToken);
    }

    public async Task<bool> IsNonWorkingDay(DateOnly day, CancellationToken cancellationToken) =>
        await _notes.AnyAsync(note => note.Date == day && note.NoteType == CalendarNoteType.NonWorkingDay.Value, cancellationToken);

    public async Task<CalendarEntry?> GetEntryById(Guid id, CancellationToken cancellationToken)
    {
        var row = await _entries
            .Where(entry => entry.Id == id)
            .Select(CalendarEntryRow.Projection)
            .SingleOrDefaultAsync(cancellationToken);
        return row?.ToDomain();
    }

    public async Task<IEnumerable<CalendarNote>> GetNotesForWeek(DateOnly weekStart, CancellationToken cancellationToken)
    {
        var week = CalendarWeekRange.For(weekStart);
        return await _notes
            .Where(note => note.Date >= week.FirstDay && note.Date <= week.LastDay)
            .OrderBy(note => note.Date).ThenBy(note => note.NoteType)
            .Select(note => new CalendarNote(note.Id, note.Date, CalendarNoteType.From(note.NoteType), note.Content))
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<CalendarAppointment>> GetPublicAppointmentsForWeek(DateOnly weekStart, CancellationToken cancellationToken)
    {
        var week = CalendarWeekRange.For(weekStart);
        var rows = await context.Set<AppointmentDto>()
            .Where(appointment => appointment.ScheduledFor >= week.StartDate && appointment.ScheduledFor <= week.EndDate
                                  && StatusesVisibleInCalendar.Contains(appointment.Status.Id)
                                  && !_entries.Any(entry => entry.AppointmentId == appointment.Id))
            .OrderBy(appointment => appointment.ScheduledFor)
            .Select(OnlineRequestRow.Projection)
            .ToListAsync(cancellationToken);

        return rows.Select(row => row.ToDomain());
    }

    public async Task<(string Email, string Language)?> GetAppointmentContact(Guid appointmentId, CancellationToken cancellationToken)
    {
        var result = await context.Set<AppointmentDto>()
            .Where(appointment => appointment.Id == appointmentId)
            .Select(appointment => new { appointment.Email, appointment.Language })
            .SingleOrDefaultAsync(cancellationToken);
        return result is null || string.IsNullOrWhiteSpace(result.Email) ? null : (result.Email, result.Language ?? "sr");
    }
}
