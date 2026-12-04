namespace Gmf.Marush.Care.Api.Tests.CodeBooks;

/// <summary>The amount limits of an online booking sum (whole RSD) and of an admin calendar entry (RSD with paras).</summary>
public static class MoneyLimit
{
    public const int BookingMaximum = 99_999_999;
    public const int BookingAboveMaximum = 100_000_000;
    public const decimal EntryMaximum = 99_999_999.99m;
    public const decimal EntryAboveMaximum = 100_000_000.00m;
    public const decimal EntryBelowMinimum = -0.01m;
}
