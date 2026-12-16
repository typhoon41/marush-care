namespace Gmf.Marush.Care.Api.Tests.CodeBooks;

/// <summary>The salon's address as a client's approval email shows it, linked to the salon on Google Maps.</summary>
public static class SalonAddress
{
    public const string MapLink = "https://maps.google.com/?cid=18145597645445495949";
    public const string Serbian = "Višegradska 25/7, 11000 Beograd";
    public const string English = "Višegradska 25/7, 11000 Belgrade";
    public const string Russian = "Вишеградская 25/7, 11000 Белград";

    public static string LinkedAs(string address) => $"href=\"{MapLink}\">{address}</a>";
}
