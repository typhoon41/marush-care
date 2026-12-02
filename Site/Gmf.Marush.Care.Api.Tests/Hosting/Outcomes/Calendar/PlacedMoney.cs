using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Calendar;

/// <summary>The answer to placing an entry with an amount, and the amount the appointment stored.</summary>
public sealed record PlacedMoney(HttpStatusCode Status, decimal? Money);
