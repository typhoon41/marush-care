using System.Security.Claims;
using Gmf.Marush.Care.Api.Models.Customers;
using Gmf.Marush.Care.Domain.Contracts.Repositories;
using Gmf.Marush.Care.Domain.Contracts.Services;
using Gmf.Marush.Care.Domain.Models;
using GMForce.Bricks.Requests;
using GMForce.Bricks.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gmf.Marush.Care.Api.Controllers;

[Route("api/[controller]")]
[Produces("application/json")]
[Consumes("application/json")]
[Authorize]
public class CustomerController(ICustomerModificationRepository customerModificationRepository,
    IUserService userService,
    ICustomerRetrievalRepository customerRetievalRepository) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CustomerDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var customer = await customerRetievalRepository.GetById(id);
        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpPost("get-all")]
    [ProducesResponseType(typeof(PaginatedResponse<CustomerListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PaginatedResponse<CustomerListItemDto>>> GetAll(CustomerFilteredPagination data)
    {
        var customers = await customerRetievalRepository.GetAll(data.Filter, data);
        return Ok(new PaginatedResponse<CustomerListItemDto>(data.PageSize)
        {
            Items = customers.Results.Select(CustomerListItemDto.From),
            TotalCount = customers.TotalCount
        });
    }

    /// <summary>The clients whose full name is exactly the one given, so a typed name is never missed beyond a search page.</summary>
    [HttpPost("find-by-name")]
    [ProducesResponseType(typeof(IEnumerable<CustomerListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IEnumerable<CustomerListItemDto>>> FindByName(ClientNameLookup lookup) =>
        Ok((await customerRetievalRepository.FindByFullName(lookup.FullName)).Select(CustomerListItemDto.From));

    [HttpPost]
    [ServiceFilter(typeof(ValidateCaptchaAttribute))]
    [ProducesResponseType(typeof(CustomerDetails), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(NewCustomerDto dto)
    {
        await Store(MapToDomain(dto));
        return Created();
    }


    [HttpPut]
    [ServiceFilter(typeof(ValidateCaptchaAttribute))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(CustomerDto dto)
    {
        await Store(MapToDomain(dto, dto.Id));
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deleted = await customerModificationRepository.Delete(id);
        return deleted ? NoContent() : NotFound();
    }

    private async Task Store(CustomerDetails customerDetails)
    {
        var userId = userService.GetUserIdFrom(Identity());
        await customerModificationRepository.Store(customerDetails, userId);
    }

    private static CustomerDetails MapToDomain(NewCustomerDto dto, Guid? id = null) => new(id, dto.Name, dto.Surname, dto.Phones, dto.Emails,
         dto.Birthday, dto.City, dto.Diagnosis, dto.Allergies, dto.Comments, dto.Remarks,
         dto.Appointments.Select(appointment => new CustomerAppointment(appointment.Date, appointment.Description)));

    private ClaimsIdentity Identity() =>
        HttpContext.User.Identity as ClaimsIdentity ?? throw new InvalidOperationException("Identity is missing");
}
