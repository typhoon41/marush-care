using System.ComponentModel.DataAnnotations;
using Gmf.Marush.Care.Api.Initialization;
using Gmf.Marush.Care.Domain.Contracts.Services;
using Gmf.Marush.Care.Domain.Models;
using GMForce.Bricks.Security;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Gmf.Marush.Care.Api.Controllers;

[Route("api/[controller]")]
[Produces("application/json")]
[Consumes("application/json")]
public class UserController(IUserService userService) : ControllerBase
{
    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicy.Login)]
    [ServiceFilter(typeof(ValidateCaptchaAttribute))]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody][Required] LoginRequest request, CancellationToken cancellationToken)
    {
        var user = GetUserFrom(request);
        var validationResult = await userService.Validate(user, cancellationToken);

        if (validationResult.Failure)
        {
            return BadRequest();
        }

        var token = userService.GenerateJwtToken(request.Email, validationResult.UserId);
        return Ok(new { Token = token });
    }

#if DEBUG
    [HttpPost("create")]
    [ServiceFilter(typeof(ValidateCaptchaAttribute))]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create([FromBody][Required] LoginRequest request, CancellationToken cancellationToken) =>
        await userService.Create(GetUserFrom(request), cancellationToken) ? Ok() : BadRequest();
#endif

    private User GetUserFrom(LoginRequest request) => new(request.Email, request.Password, GetUserRequestDetails());

    private UserRequestDetails GetUserRequestDetails()
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var headers = Request.Headers;
        var userAgent = headers.UserAgent.ToString();
        var referer = headers.Referer.ToString();

        return new UserRequestDetails(ipAddress ?? string.Empty, userAgent, referer);
    }
}
