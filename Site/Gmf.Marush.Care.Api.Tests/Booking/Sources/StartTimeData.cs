using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

/// <summary>A requested start time and the answer the validator gives for it.</summary>
public sealed record StartTimeData(TimeOnly Start, HttpStatusCode Expected);
