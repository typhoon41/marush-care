namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

/// <summary>A sum and a duration the API stores as sent, without checking them against the catalog.</summary>
public sealed record UncheckedAmountData(int Sum, int Duration);
