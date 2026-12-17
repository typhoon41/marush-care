namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Calendar;

/// <summary>What booking a first-time client from the calendar stored: how many clients have the phone, the client's name and emails, and the appointment.</summary>
public sealed record BookedNewClient(int ClientsWithPhone, string? Name, string? Surname, int Emails, PlacedAppointment Placement);
