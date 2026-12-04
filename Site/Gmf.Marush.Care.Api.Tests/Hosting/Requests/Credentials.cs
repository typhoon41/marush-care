namespace Gmf.Marush.Care.Api.Tests.Hosting.Requests;

/// <summary>The body api/user/login and api/user/create read.</summary>
public sealed record Credentials(string Email, string Password)
{
    private const string FakePassword = "fake-password-for-tests";

    public static Credentials Unique() => new($"created-{Guid.NewGuid():N}", FakePassword);
}
