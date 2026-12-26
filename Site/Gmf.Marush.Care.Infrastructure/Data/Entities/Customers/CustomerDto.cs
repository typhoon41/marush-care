using GMForce.NDDD.Persistance;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;

namespace Gmf.Marush.Care.Infrastructure.Data.Entities.Customers;

public record CustomerDto : EntityDto
{
    public string Name { get; set; } = string.Empty;
    public string Surname { get; set; } = string.Empty;
    public CustomerPropertiesDto? Properties { get; set; }
    public IList<AppointmentDto> Appointments { get; } = [];
    public IList<CustomerPhoneDto> Phones { get; } = [];
    public IList<CustomerEmailDto> Emails { get; } = [];

    public static CustomerDto MapFrom(CustomerDto target, CustomerDetails customer, UserDto user, DateTimeOffset editedAt)
    {
        target.Name = customer.Name;
        target.Surname = customer.Surname;
        target.Properties ??= new CustomerPropertiesDto();

        target.Properties.DateOfBirth = customer.Birthday;
        target.Properties.PlaceOfResidence = customer.City ?? string.Empty;
        target.Properties.Diagnosis = customer.Diagnosis ?? string.Empty;
        target.Properties.Allergies = customer.Allergies ?? string.Empty;
        target.Properties.Comments = customer.Comments ?? string.Empty;
        target.Properties.Notes = customer.Remarks ?? string.Empty;
        target.Properties.LastEditAt = editedAt.UtcDateTime;
        target.Properties.LastEditedBy = user;

        return target;
    }

    public Customer MapToCustomer()
    {
        var email = Emails.FirstOrDefault()?.Email ?? string.Empty;
        var phone = Phones.FirstOrDefault()?.PhoneNumber ?? string.Empty;
        return new Customer(Id, Name, Surname, email, phone);
    }
}
