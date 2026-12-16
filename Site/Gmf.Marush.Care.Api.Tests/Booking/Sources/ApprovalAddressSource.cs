namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

public static class ApprovalAddressSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        Row(new ApprovalAddressData(Language.Serbian, EmailSubject.SerbianApproval, SalonAddress.Serbian)),
        Row(new ApprovalAddressData(Language.English, EmailSubject.EnglishApproval, SalonAddress.English)),
        Row(new ApprovalAddressData(Language.Russian, EmailSubject.RussianApproval, SalonAddress.Russian))
    ];

    private static TestCaseData Row(ApprovalAddressData data) => new TestCaseData(data).SetArgDisplayNames(data.Language);
}
