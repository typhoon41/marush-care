namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

public static class VisitorLanguageSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new VisitorLanguageData(AcceptLanguage: "en", StoredLanguage: "en")),
        new(new VisitorLanguageData(AcceptLanguage: "ru", StoredLanguage: "ru")),
        new(new VisitorLanguageData(AcceptLanguage: "de", StoredLanguage: "sr"))
    ];
}
