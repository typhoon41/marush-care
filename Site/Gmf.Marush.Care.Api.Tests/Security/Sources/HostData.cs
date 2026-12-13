using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Security.Sources;

/// <summary>A Host header and the status a staff endpoint answers an anonymous caller with under it.</summary>
public sealed record HostData(string Host, HttpStatusCode Expected);
