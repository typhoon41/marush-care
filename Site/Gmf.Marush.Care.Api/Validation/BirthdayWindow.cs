namespace Gmf.Marush.Care.Api.Validation;

/// <summary>The birthdays a client card accepts: up to today, and less than a hundred years ago.</summary>
public sealed class BirthdayWindow(DateOnly today)
{
    private const int OldestAge = 100;

    public bool Contains(DateOnly birthday) => birthday <= today && birthday > today.AddYears(-OldestAge);
}
