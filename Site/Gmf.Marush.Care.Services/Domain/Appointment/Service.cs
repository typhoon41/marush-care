using GMForce.NDDD.Abstractions;
using Gmf.Marush.Care.Domain.Contracts.Repositories;
using Gmf.Marush.Care.Domain.Contracts.Services;
using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Services.Domain.Appointment;

public class Service(IAppointmentRepository appointmentRepository, ICustomerRetrievalRepository customerRepository) : IAppointmentService
{
    public async Task<Guid> Schedule(Customer customer, Period appointment, TreatmentSelection treatments, CancellationToken cancellationToken)
    {
        var existingCustomer = await customerRepository.FindCustomerBy(customer.Email, customer.Phone, cancellationToken);
        if (existingCustomer is null)
        {
            return await appointmentRepository.ScheduleNew(customer, appointment, treatments, cancellationToken);
        }

        var customerFound = new ExistingCustomer(existingCustomer, customer);
        return await appointmentRepository.ScheduleExisting(customerFound, appointment, treatments, cancellationToken);
    }
}
