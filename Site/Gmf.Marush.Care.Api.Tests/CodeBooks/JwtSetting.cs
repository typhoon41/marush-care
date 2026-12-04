namespace Gmf.Marush.Care.Api.Tests.CodeBooks;

/// <summary>Configuration keys of the JWT the API issues and validates; MarushApiFactory.Setting reads their values.</summary>
public static class JwtSetting
{
    public const string Key = "Jwt:Key";
    public const string Issuer = "Jwt:Issuer";
    public const string Audience = "Jwt:Audience";
}
