using System.Globalization;

namespace Gmf.Marush.Care.Api.Tests.CodeBooks;

/// <summary>Phone numbers in the formats the API accepts and refuses, and unique ones for clients matched by phone.</summary>
public static class PhoneNumber
{
    private const int FirstUniqueSubscriber = 10_000_000;
    private static int _issued;

    public const string Mobile = "0641234567";

    public const string International = "+381641234567";

    public const string Landline = "0111234567";

    /// <summary>A valid mobile number no other test in the run gets, so a client found by phone is the test's own.</summary>
    public static string Unique() =>
        $"06{(FirstUniqueSubscriber + Interlocked.Increment(ref _issued)).ToString(CultureInfo.InvariantCulture)}";
}
