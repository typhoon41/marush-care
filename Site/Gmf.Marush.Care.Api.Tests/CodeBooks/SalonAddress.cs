namespace Gmf.Marush.Care.Api.Tests.CodeBooks;

/// <summary>The salon's address as a client's approval email shows it, linked to the salon on Google Maps.</summary>
public static class SalonAddress
{
    public const string MapLink = "https://www.google.com/maps/search/?api=1&amp;query=Vi%C5%A1egradska%2025%2C%2011000%20Beograd%2C%20Srbija";
    public const string Serbian = "Višegradska 25/7, 11000 Beograd";
    public const string English = "Višegradska 25/7, 11000 Belgrade";
    public const string Russian = "Вишеградская 25/7, 11000 Белград";

    public static string LinkedAs(string address) => $"href=\"{MapLink}\">{address}</a>";
}
