using Gmf.Marush.Care.Api.Models.Customers;
using Gmf.Marush.Care.Api.Tests.Customers.Sources;
using Gmf.Marush.Care.Api.Validation;

namespace Gmf.Marush.Care.Api.Tests.Customers;

/// <summary>The birthdays a client card may carry, counted in Belgrade days.</summary>
public sealed class BirthdayFixture
{
    [TestCaseSource(typeof(BirthdaySource), nameof(BirthdaySource.Cases))]
    public async Task AcceptOnlyPlausibleDays(BirthdayData day)
    {
        var validator = new NewCustomerDtoValidator(new FixedClock(BirthdaySource.Now));

        var result = await validator.ValidateAsync(CardWith(day.Birthday), TestContext.CurrentContext.CancellationToken);

        result.IsValid.ShouldEqual(day.Accepted);
    }

    private static NewCustomerDto CardWith(DateOnly? birthday) => new()
    {
        Name = ClientName.Jana.Name,
        Surname = ClientName.Jana.Surname,
        Phones = [PhoneNumber.Unique()],
        Birthday = birthday
    };
}
