using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Booking;

/// <summary>The answer to one online request, the rows it stored and its emails in sending order, delivered and failed.</summary>
public sealed record BookingEmails(HttpStatusCode Status, int StoredBookings, IReadOnlyList<SentEmail> Delivered, IReadOnlyList<SentEmail> Failed);
