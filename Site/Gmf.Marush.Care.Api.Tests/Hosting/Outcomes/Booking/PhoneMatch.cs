using Gmf.Marush.Care.Infrastructure.Data.Entities.Customers;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Booking;

/// <summary>The clients stored with one phone after an online request: how many, and the first one's name and emails.</summary>
public sealed record PhoneMatch(int Clients, string? FullName, IReadOnlyList<string> Emails)
{
    public static PhoneMatch From(IReadOnlyList<Guid> clients, CustomerDto? first)
    {
        ArgumentNullException.ThrowIfNull(clients);
        return new(clients.Count, first is null ? null : $"{first.Name} {first.Surname}", [.. first?.Emails.Select(email => email.Email) ?? []]);
    }

    public static PhoneMatch OneClient(PersonName person, string email)
    {
        ArgumentNullException.ThrowIfNull(person);
        return new(1, person.FullName, [email]);
    }
}
