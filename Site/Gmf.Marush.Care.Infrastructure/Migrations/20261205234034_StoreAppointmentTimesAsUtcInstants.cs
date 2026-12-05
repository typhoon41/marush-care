using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gmf.Marush.Care.Infrastructure.Migrations
{
    /// <summary>
    /// Calendar entries and client-card visits stored the salon's wall-clock time with a zero offset; online requests
    /// without an entry already stored the UTC instant. This turns the wall-clock rows into UTC instants of Belgrade time
    /// ("Central Europe Standard Time" in SQL Server), and Down turns them back. Both pick the same rows.
    /// </summary>
    public partial class StoreAppointmentTimesAsUtcInstants : Migration
    {
        private const string WallClockRows = """
            FROM Appointments AS appointment
            WHERE appointment.BookedOnline = 0
               OR EXISTS (SELECT 1 FROM CalendarEntries AS entry WHERE entry.AppointmentId = appointment.Id)
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql($"""
            UPDATE appointment SET
                ScheduledFor = (CAST(appointment.ScheduledFor AS datetime2) AT TIME ZONE N'Central Europe Standard Time') AT TIME ZONE N'UTC',
                ExpectedEndTime = (CAST(appointment.ExpectedEndTime AS datetime2) AT TIME ZONE N'Central Europe Standard Time') AT TIME ZONE N'UTC'
            {WallClockRows}
            """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql($"""
            UPDATE appointment SET
                ScheduledFor = TODATETIMEOFFSET(CAST(appointment.ScheduledFor AT TIME ZONE N'Central Europe Standard Time' AS datetime2), 0),
                ExpectedEndTime = TODATETIMEOFFSET(CAST(appointment.ExpectedEndTime AT TIME ZONE N'Central Europe Standard Time' AS datetime2), 0)
            {WallClockRows}
            """);
    }
}
