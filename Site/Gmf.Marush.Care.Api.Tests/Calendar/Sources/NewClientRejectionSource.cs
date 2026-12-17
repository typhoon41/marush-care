namespace Gmf.Marush.Care.Api.Tests.Calendar.Sources;

public static class NewClientRejectionSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new NewClientRejectionData("landline phone", NewClientBody.For(ClientName.Mila) with { Phone = PhoneNumber.Landline }, WithChosenClient: false,
            Field: "newClient.phone", Messages: [ValidationMessage.Phone])),
        new(new NewClientRejectionData("blank phone", NewClientBody.For(ClientName.Mila) with { Phone = string.Empty }, WithChosenClient: false,
            Field: "newClient.phone", Messages: [ValidationMessage.Required, ValidationMessage.Phone])),
        new(new NewClientRejectionData("blank surname", NewClientBody.For(ClientName.Mila) with { Surname = " " }, WithChosenClient: false,
            Field: "newClient.surname", Messages: [ValidationMessage.Required])),
        new(new NewClientRejectionData("chosen client too", NewClientBody.For(ClientName.Mila), WithChosenClient: true,
            Field: "newClient", Messages: ["Izaberite postojećeg klijenta ili unesite novog, ne oba."]))
    ];
}
