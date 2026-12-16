namespace Gmf.Marush.Care.Api.Tests.Calendar.Sources;

public static class NewClientRejectionSource
{
    private const string PhoneMessage = "Telefon mora biti u formatu 06XXXXXXXX ili +XXXXXXXXXXXX.";

    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new NewClientRejectionData("landline phone", new("Mila", "Lukić", "0111234567"), WithChosenClient: false, Field: "newClient.phone", Messages: [PhoneMessage])),
        new(new NewClientRejectionData("blank phone", new("Mila", "Lukić", ""), WithChosenClient: false, Field: "newClient.phone", Messages: ["Telefon je obavezan.", PhoneMessage])),
        new(new NewClientRejectionData("blank surname", new("Mila", " ", "0651234567"), WithChosenClient: false, Field: "newClient.surname", Messages: ["Prezime je obavezno."])),
        new(new NewClientRejectionData("chosen client too", new("Mila", "Lukić", "0651234567"), WithChosenClient: true, Field: "newClient", Messages: ["Izaberite postojećeg klijenta ili unesite novog, ne oba."]))
    ];
}
