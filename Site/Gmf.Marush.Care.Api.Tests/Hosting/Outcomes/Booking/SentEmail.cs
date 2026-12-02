using Gmf.Mail.Common.Models;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Booking;

/// <summary>Who an email went to and its subject: what tests compare about an email without its HTML.</summary>
public sealed record SentEmail(IReadOnlyList<string> To, string Subject)
{
    public static SentEmail From(EmailMessage email)
    {
        ArgumentNullException.ThrowIfNull(email);
        return new([.. email.To], email.Subject);
    }

    public static SentEmail Addressed(string address, string subject) => new([address], subject);
}
