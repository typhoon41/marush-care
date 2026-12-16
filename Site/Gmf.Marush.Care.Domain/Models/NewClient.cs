namespace Gmf.Marush.Care.Domain.Models;

/// <summary>A first-time client named while booking on the calendar: stored with a phone and no email.</summary>
public record NewClient(string Name, string Surname, string Phone)
{
    public CustomerDetails ToDetails() => new(null, Name, Surname, [Phone], [],
        null, null, null, null, null, null, []);
}
