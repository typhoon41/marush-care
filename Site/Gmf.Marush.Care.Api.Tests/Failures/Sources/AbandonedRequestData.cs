namespace Gmf.Marush.Care.Api.Tests.Failures.Sources;

/// <summary>A failure, whether its client is gone, and the status it ends with; null leaves it to the error handler.</summary>
public sealed record AbandonedRequestData(string Failure, Exception Exception, bool ClientIsGone, int? ExpectedStatus);
