namespace Gmf.Marush.Care.Api.Tests.Hosting.Requests;

/// <summary>The body the client list posts to api/customer/get-all.</summary>
public sealed record ClientListQuery(int PageNumber, int PageSize, string Filter = "");
