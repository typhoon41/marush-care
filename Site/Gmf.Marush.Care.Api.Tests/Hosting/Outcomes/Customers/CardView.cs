namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Customers;

/// <summary>How many appointments a client has stored, against the visit dates the client card shows.</summary>
public sealed record CardView(int StoredAppointments, IReadOnlyList<string?> ShownVisitDates);
