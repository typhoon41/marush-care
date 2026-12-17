namespace Gmf.Marush.Care.Api.Tests.Hosting.Requests;

/// <summary>A first-time client the calendar entry dialog sends instead of a chosen client's id.</summary>
public sealed record NewClientBody(string Name, string Surname, string Phone)
{
    /// <summary>The person with a phone no other test uses, so the client it creates is found by that phone.</summary>
    public static NewClientBody For(PersonName person)
    {
        ArgumentNullException.ThrowIfNull(person);
        return new(person.Name, person.Surname, PhoneNumber.Unique());
    }
}
