namespace Gmf.Marush.Care.Api.Tests.Security.Sources;

/// <summary>A browser origin and the origin the API's preflight answer allows for it, if any.</summary>
public sealed record OriginData(string Origin, string? Expected);
