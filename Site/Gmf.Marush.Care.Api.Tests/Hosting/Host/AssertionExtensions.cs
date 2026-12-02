namespace Gmf.Marush.Care.Api.Tests.Hosting.Host;

/// <summary>The one assertion a test makes, comparing a whole outcome property by property.</summary>
public static class AssertionExtensions
{
    public static void ShouldEqual<T>(this T actual, T expected) => Assert.That(actual, Is.EqualTo(expected).UsingPropertiesComparer());

    public static void ShouldDiffer<T>(this T actual, T other) => Assert.That(actual, Is.Not.EqualTo(other));
}
