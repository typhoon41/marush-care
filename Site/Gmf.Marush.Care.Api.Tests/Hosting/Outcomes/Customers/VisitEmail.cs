using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Customers;

/// <summary>The answer to a client-card request and the email its visit was left with: null when the client has none.</summary>
public sealed record VisitEmail(HttpStatusCode Status, string? Email);
