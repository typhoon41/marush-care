namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

/// <summary>The language a client booked in, the approval email's subject and the address it links to.</summary>
public sealed record ApprovalAddressData(string Language, string ExpectedSubject, string ExpectedAddress);
