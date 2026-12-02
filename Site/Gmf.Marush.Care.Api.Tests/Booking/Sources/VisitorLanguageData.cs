namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

/// <summary>The language a visitor browses in, and the language the request is stored in.</summary>
public sealed record VisitorLanguageData(string AcceptLanguage, string StoredLanguage);
