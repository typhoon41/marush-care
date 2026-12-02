using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Security;

/// <summary>The answers to creating a user through api/user/create and then logging in with it.</summary>
public sealed record UserCreation(HttpStatusCode Create, HttpStatusCode Login);
