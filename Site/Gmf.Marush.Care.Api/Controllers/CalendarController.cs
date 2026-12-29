using System.Security.Claims;
using Gmf.Marush.Care.Api.Models.Calendar;
using Gmf.Marush.Care.Domain.Contracts.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gmf.Marush.Care.Api.Controllers;

[Route("api/[controller]")]
[Produces("application/json")]
[Consumes("application/json")]
[Authorize]
public class CalendarController(ICalendarService calendarService, IUserService userService) : ControllerBase
{
    [HttpGet("week")]
    [ProducesResponseType(typeof(CalendarWeekDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetWeek([FromQuery] DateOnly weekStart, CancellationToken cancellationToken) =>
        Ok(CalendarWeekDto.MapFrom(await calendarService.GetWeek(weekStart, cancellationToken)));

    [HttpPost("entry")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateEntry(NewCalendarEntryDto request, CancellationToken cancellationToken) =>
        await calendarService.CreateEntry(request.ToDomain(Guid.NewGuid()), request.NewClient?.ToDomain(), UserId(), cancellationToken)
            ? Created() : NotFound();

    [HttpPut("entry/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateEntry(Guid id, NewCalendarEntryDto request, CancellationToken cancellationToken) =>
        await calendarService.UpdateEntry(id, request.ToDomain(id), request.NewClient?.ToDomain(), UserId(), cancellationToken)
            ? NoContent() : NotFound();

    [HttpDelete("entry/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteEntry(Guid id, CancellationToken cancellationToken) =>
        await calendarService.DeleteEntry(id, cancellationToken) ? NoContent() : NotFound();

    [HttpPost("note")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpsertNote(NewCalendarNoteDto request, CancellationToken cancellationToken)
    {
        await calendarService.UpsertNote(request.ToDomain(), cancellationToken);
        return NoContent();
    }

    [HttpDelete("note/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteNote(Guid id, CancellationToken cancellationToken) =>
        await calendarService.DeleteNote(id, cancellationToken) ? NoContent() : NotFound();

    private Guid UserId() => userService.GetUserIdFrom(
        HttpContext.User.Identity as ClaimsIdentity ?? throw new InvalidOperationException("Identity is missing"));
}
