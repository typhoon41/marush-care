namespace Gmf.Marush.Care.Domain.Models;

/// <summary>A stored client booking again: the stored identity and name, with the contact details given on this booking.</summary>
public class ExistingCustomer(Customer stored, Customer given) :
    Customer(stored.Id, stored.Name, stored.Surname, given.Email, given.Phone);
