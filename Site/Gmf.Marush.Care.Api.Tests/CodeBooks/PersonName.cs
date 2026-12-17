namespace Gmf.Marush.Care.Api.Tests.CodeBooks;

/// <summary>A client's first name and surname, as the client card and the booking form send them.</summary>
public sealed record PersonName(string Name, string Surname)
{
    public string FullName => $"{Name} {Surname}";
}
