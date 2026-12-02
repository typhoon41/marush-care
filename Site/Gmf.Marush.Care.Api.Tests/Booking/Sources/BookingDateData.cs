using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

/// <summary>A requested day (named by its place in the booking window) and the answer the validator gives for it.</summary>
public sealed record BookingDateData(string Day, DateOnly Date, HttpStatusCode Expected);
