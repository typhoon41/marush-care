using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

/// <summary>The name and surname on a booking and the answer the validator gives for them.</summary>
public sealed record VisitorNameData(string Case, string Name, string Surname, HttpStatusCode Expected);
