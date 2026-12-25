namespace Gmf.Marush.Care.Api.Tests.Hosting.Host;

/// <summary>The one assertion a test makes, comparing a whole outcome property by property.</summary>
public static class AssertionExtensions
{
    extension<T>(T actual)
    {
        public void ShouldEqual(T expected) => Assert.That(actual, Is.EqualTo(expected).UsingPropertiesComparer());

        public void ShouldDiffer(T other) => Assert.That(actual, Is.Not.EqualTo(other));
    }
}
