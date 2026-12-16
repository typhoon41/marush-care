using System.Net;
using Gmf.Marush.Care.Api.Resources;

namespace Gmf.Marush.Care.Api.Models.Templates;

internal class AppointmentConfirmationTemplate(string phoneNumber, string date) : BaseMarushTemplate
{
    /// <summary>
    /// The salon on Google Maps. Without an explicit link, mail apps turn the bare street name into a map search of their
    /// own and can land on a Višegradska outside Belgrade.
    /// </summary>
    public const string SalonMapLink = "https://www.google.com/maps/search/?api=1&amp;query=Vi%C5%A1egradska%2025%2C%2011000%20Beograd%2C%20Srbija";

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
