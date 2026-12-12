using System.Net;

namespace Gmf.Marush.Care.Api.Models.Templates;

internal class AppointmentRequestTemplate(AppointmentRequest appointment,
    Uri acceptLink, Uri rejectLink, string phoneNumber, Guid appointmentId) : BaseMarushRequestTemplate(appointment, phoneNumber)
{
    private readonly AppointmentRequest _appointment = appointment;

    protected override string FileName => "appointment-request.html";

    protected override IEnumerable<KeyValuePair<string, string>> AdditionalReplacements() => new Dictionary<string, string>()
    {
        { "{{date}}", Appointment.SerbianAppointmentStart },
        { "{{client}}", WebUtility.HtmlEncode(_appointment.FullName) },
        { "{{accept-link}}", WebUtility.HtmlEncode(acceptLink.AbsoluteUri) },
        { "{{reject-link}}", WebUtility.HtmlEncode(rejectLink.AbsoluteUri) },
        { "{{services}}", GenerateListFrom(Appointment.SerbianTreatments) },
        { "{{appointmentId}}", appointmentId.ToString() }
    };
}
