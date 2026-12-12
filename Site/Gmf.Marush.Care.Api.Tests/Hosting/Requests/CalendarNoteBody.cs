namespace Gmf.Marush.Care.Api.Tests.Hosting.Requests;

/// <summary>The body api/calendar/note reads.</summary>
public sealed record CalendarNoteBody(string Date, string NoteType, string Content)
{
    public static CalendarNoteBody NonWorkingDay(DateOnly date) => new(WireFormat.Date(date), "NonWorkingDay", string.Empty);
}
