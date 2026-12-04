namespace Gmf.Marush.Care.Api.Tests.Calendar.Sources;

public static class OffGridTimeSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new OffGridTimeData(Start: new TimeOnly(17, 45), End: new TimeOnly(22, 0), Field: "endTime", Messages: ["Termin ne može trajati duže od 4 sata."])),
        new(new OffGridTimeData(Start: new TimeOnly(18, 0), End: new TimeOnly(22, 15), Field: "endTime", Messages: ["Vreme kraja mora biti između 11:00 i 22:00.", "Termin ne može trajati duže od 4 sata."])),
        new(new OffGridTimeData(Start: new TimeOnly(14, 10), End: new TimeOnly(15, 10), Field: "startTime", Messages: ["Vreme početka mora biti na 15 minuta."])),
        new(new OffGridTimeData(Start: new TimeOnly(10, 45), End: new TimeOnly(11, 45), Field: "startTime", Messages: ["Vreme početka mora biti između 11:00 i 22:00."])),
        new(new OffGridTimeData(Start: new TimeOnly(14, 0), End: new TimeOnly(14, 0), Field: "endTime", Messages: ["Vreme kraja mora biti posle vremena početka."]))
    ];
}
