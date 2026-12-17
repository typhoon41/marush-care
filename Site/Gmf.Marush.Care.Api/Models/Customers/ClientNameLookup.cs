using Gmf.Marush.Care.Infrastructure.Data.Configurations.Customers;

namespace Gmf.Marush.Care.Api.Models.Customers;

/// <summary>A client's full name typed in the calendar entry dialog, looked up exactly rather than as a search.</summary>
public class ClientNameLookup
{
    /// <summary>A name and a surname of the stored length, with the space between them.</summary>
    public const int FullNameLength = (2 * CustomerConfiguration.DefaultLength) + 1;

    public string FullName { get; set; } = string.Empty;
}
