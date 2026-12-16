namespace Gmf.Marush.Care.Api.Tests.CodeBooks;

/// <summary>Subjects of the emails the API sends, in the language each one is sent in.</summary>
public static class EmailSubject
{
    public const string OwnerRequest = "Marush: Space of Care - zahtev za zakazivanje termina";
    public const string SerbianCustomerRequest = "Marush: Space of Care - zahtev za zakazivanje termina je podnet";
    public const string SerbianApproval = "Marush: Space of Care - zahtev za zakazivanje termina je odobren";
    public const string EnglishApproval = "Marush: Space of Care - appointment request has been accepted";
    public const string RussianApproval = "Marush: Space of Care — запрос на прием принят";
    public const string EnglishRejection = "Marush: Space of Care - appointment request has been rejected";
    public const string SerbianReschedule = "Marush: Space of Care - termin je promenjen";
    public const string UnhandledException = "Unhandled exception occurred!";
}
