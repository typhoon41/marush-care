using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>A phone number on a booking and the answer the validator gives for it.</summary>
public sealed record PhoneData(string Phone, HttpStatusCode Expected);
