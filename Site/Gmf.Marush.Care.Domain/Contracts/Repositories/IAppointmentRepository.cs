using GMForce.NDDD.Abstractions;
using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Domain.Contracts.Repositories;

public interface IAppointmentRepository
{
    void DetachAll();
    Task<Guid> ScheduleNew(Customer customer, Period appointment, TreatmentSelection treatments, CancellationToken cancellationToken);
    Task<Guid> ScheduleExisting(ExistingCustomer customer, Period appointment, TreatmentSelection treatments, CancellationToken cancellationToken);

    /// <summary>Takes no cancellation token: the client is emailed before the commit, so a decision once started must finish.</summary>
    Task<(string Email, string Language, DateTimeOffset Start)?> Make(AppointmentDecision decision);
}
