namespace Gmf.Marush.Care.Infrastructure.Injection.Configuration;

/// <summary>Where the public site is served. Links sent by email and the allowed browser origin come from here, never from a request's Host.</summary>
public class SiteSettings
{
    public Uri Url { get; set; } = new("https://marushcare.com");

    /// <summary>The browser origin: scheme, host and port, without the trailing slash a Uri prints.</summary>
    public string Origin => Url.GetLeftPart(UriPartial.Authority);
}
