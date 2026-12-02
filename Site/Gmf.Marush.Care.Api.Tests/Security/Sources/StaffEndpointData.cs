namespace Gmf.Marush.Care.Api.Tests.Security.Sources;

/// <summary>A staff-only endpoint, as an HTTP method and a route.</summary>
public sealed record StaffEndpointData(string Method, string Route);
