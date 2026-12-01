namespace Gmf.Marush.Care.Api.Tests.Hosting;

/// <summary>How many appointments a client has stored, against the visit dates the client card shows.</summary>
public sealed record CardView(int StoredAppointments, IReadOnlyList<string?> ShownVisitDates);
