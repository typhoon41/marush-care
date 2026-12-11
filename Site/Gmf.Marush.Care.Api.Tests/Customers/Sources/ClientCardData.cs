using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Customers.Sources;

/// <summary>A new client card and the answer api/customer gives for it.</summary>
public sealed record ClientCardData(string Case, CustomerCardBody Card, HttpStatusCode Expected);
