namespace Gmf.Marush.Care.Api.Tests.CodeBooks;

/// <summary>The people tests book for and keep records of.</summary>
public static class ClientName
{
    public static PersonName Jana => new("Jana", "Ilić");

    /// <summary>A client whose full name contains <see cref="Jana"/>'s, so a search finds both and an exact lookup only one.</summary>
    public static PersonName Janaina => new("Janaina", "Ilić");

    public static PersonName Ana => new("Ana", "Petrović");

    /// <summary>The same client as <see cref="Ana"/>, giving a pet name on a later booking.</summary>
    public static PersonName Anica => new("Anica", "Petrović");

    /// <summary>A client with a double surname, split at the first space like the calendar dialog splits it.</summary>
    public static PersonName Mila => new("Mila", "Jovanović Lukić");

    public static PersonName Sara => new("Sara", "Pavlović");

    public static PersonName Tea => new("Tea", "Radovanović");

    public static PersonName Lana => new("Lana", "Kostić");
}
