using System.Globalization;
using Gmf.DDD.Common.Abstractions;
using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Api.Models;

public record AppointmentRequest
{
    public string Name { get; set; } = string.Empty;
    public string Surname { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public IEnumerable<string> Treatments { get; set; } = [];
    public IEnumerable<string> SerbianTreatments { get; set; } = [];
    public int Sum { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly Time { get; set; }
    public int Duration { get; set; }

    internal Customer Customer => new(Guid.Empty, Name, Surname, Email, Phone);
    internal TreatmentSelection Selection => new([.. SerbianTreatments], Sum);
    internal string FullName => $"{Name} {Surname}";
    internal string FormattedAppointmentStart => WallClockStart.ToString("g", CultureInfo.CurrentCulture);
    internal string SerbianAppointmentStart => WallClockStart.ToString("g", new CultureInfo("sr"));
    private DateTime WallClockStart => Date.ToDateTime(Time);

    internal Period Period()
    {
        var start = SalonTimeZone.Instant(Date, Time);
        return new Period(start, start.AddMinutes(Duration));
    }
}
