namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

/// <summary>A sum outside 0 to 99,999,999 RSD, which the booking validator rejects.</summary>
public sealed record RejectedSumData(int Sum);
