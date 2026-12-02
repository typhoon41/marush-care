using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Security.Sources;

/// <summary>
/// A token crafted for one variation of the configured JWT settings (a null setting means the configured value), when
/// it expires relative to now, and the answer the API gives to it.
/// </summary>
public sealed record CraftedTokenData(string Variation, string? Key, string? Issuer, string? Audience, int ExpiresInMinutes, HttpStatusCode Expected);
