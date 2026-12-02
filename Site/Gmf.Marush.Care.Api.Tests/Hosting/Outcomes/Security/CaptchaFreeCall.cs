using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Security;

/// <summary>A call to a captcha-protected endpoint made without Captcha headers, and the environment it ran in.</summary>
public sealed record CaptchaFreeCall(string Environment, bool CaptchaHeaderSent, HttpStatusCode Status)
{
    public static CaptchaFreeCall From(HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);
        return new(MarushApiFactory.EnvironmentName, response.RequestMessage?.Headers.Contains("Captcha") ?? false, response.StatusCode);
    }

    public static CaptchaFreeCall Accepted(HttpStatusCode status) => new(MarushApiFactory.EnvironmentName, false, status);
}
