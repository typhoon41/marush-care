using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Customers;

/// <summary>The answer to saving a client card and the client's stored appointments afterwards, ordered by start.</summary>
public sealed record CardSave(HttpStatusCode Status, IReadOnlyList<StoredVisit> Visits);
