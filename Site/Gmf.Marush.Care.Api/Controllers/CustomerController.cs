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
    ICustomerRetrievalRepository customerRetrievalRepository) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CustomerDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var customer = await customerRetrievalRepository.GetById(id, cancellationToken);
        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpPost("get-all")]
    [ProducesResponseType(typeof(PaginatedResponse<CustomerListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PaginatedResponse<CustomerListItemDto>>> GetAll(CustomerFilteredPagination data, CancellationToken cancellationToken)
    {
        var customers = await customerRetrievalRepository.GetAll(data.Filter, data, cancellationToken);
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
    public async Task<ActionResult<IEnumerable<CustomerListItemDto>>> FindByName(ClientNameLookup lookup, CancellationToken cancellationToken) =>
        Ok((await customerRetrievalRepository.FindByFullName(lookup.FullName, cancellationToken)).Select(CustomerListItemDto.From));

    [HttpPost]
    [ServiceFilter(typeof(ValidateCaptchaAttribute))]
    [ProducesResponseType(typeof(CustomerDetails), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(NewCustomerDto dto, CancellationToken cancellationToken)
    {
        await Store(dto.ToDomain(), cancellationToken);
        return Created();
    }

    [HttpPut]
    [ServiceFilter(typeof(ValidateCaptchaAttribute))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(CustomerDto dto, CancellationToken cancellationToken)
    {
        await Store(dto.ToDomain(), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await customerModificationRepository.Delete(id, cancellationToken) ? NoContent() : NotFound();

    private async Task Store(CustomerDetails customerDetails, CancellationToken cancellationToken)
    {
        var userId = userService.GetUserIdFrom(Identity());
        await customerModificationRepository.Store(customerDetails, userId, cancellationToken);
    }

    private ClaimsIdentity Identity() =>
        HttpContext.User.Identity as ClaimsIdentity ?? throw new InvalidOperationException("Identity is missing");
}
