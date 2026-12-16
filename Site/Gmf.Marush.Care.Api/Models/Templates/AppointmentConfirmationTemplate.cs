using System.Net;
using Gmf.Marush.Care.Api.Resources;

namespace Gmf.Marush.Care.Api.Models.Templates;

internal class AppointmentConfirmationTemplate(string phoneNumber, string date) : BaseMarushTemplate
{
    /// <summary>
    /// The salon's Google Maps business page, the same place the contact page embeds. Without an explicit link, mail apps
    /// turn the bare street name into a map search of their own and can land on a Višegradska outside Belgrade.
    /// </summary>
    public const string SalonMapLink = "https://maps.google.com/?cid=18145597645445495949";

    protected override string FileName => "appointment-confirmation.html";
    protected override IDictionary<string, string> Replacements { get; } = new Dictionary<string, string>()
    {
        { "{{title}}", Labels.AppointmentAcceptedSubtitle },
        { "{{text}}", Labels.AppointmentAcceptedText },
        { "{{location}}", Labels.Location },
        { "{{location-value}}", Labels.SalonAddress },
        { "{{location-link}}", SalonMapLink },
        { "{{date}}", Labels.AppointmentTime },
        { "{{date-value}}", WebUtility.HtmlEncode(date) },
        { "{{disclaimer}}", Labels.Disclaimer },
        { "{{phone-number}}", phoneNumber },
        { "{{phone-number-formatted}}", phoneNumber.ToFormattedPhone() }
    };
}
