namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

public static class VisitorLanguageSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new VisitorLanguageData(AcceptLanguage: Language.English, StoredLanguage: Language.English)),
        new(new VisitorLanguageData(AcceptLanguage: Language.Russian, StoredLanguage: Language.Russian)),
        new(new VisitorLanguageData(AcceptLanguage: Language.Unsupported, StoredLanguage: Language.Serbian))
    ];
}
