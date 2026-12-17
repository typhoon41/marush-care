using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Api.Models.Calendar;
public record NewCalendarClientDto
{
    public string Name { get; init; } = string.Empty;
    public string Surname { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;

    public NewClient ToDomain() => new(Name.Trim(), Surname.Trim(), Phone.Trim());
}
