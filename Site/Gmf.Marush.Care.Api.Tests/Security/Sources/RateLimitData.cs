using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Security.Sources;

/// <summary>One anonymous request to a limited endpoint, and the statuses three of them in a row are answered with.</summary>
public sealed record RateLimitData(Func<MarushApiFactory, Task<HttpStatusCode>> Send, IReadOnlyList<HttpStatusCode> Expected);
