namespace Gmf.Marush.Care.Api.Tests.Hosting.Requests;

/// <summary>A first-time client the calendar entry dialog sends instead of a chosen client's id.</summary>
public sealed record NewClientBody(string Name, string Surname, string Phone);
