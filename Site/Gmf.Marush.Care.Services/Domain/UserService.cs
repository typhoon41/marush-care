using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GMForce.NDDD.Contracts;
using Gmf.Marush.Care.Domain.Contracts.Repositories;
using Gmf.Marush.Care.Domain.Contracts.Services;
using Gmf.Marush.Care.Domain.Events.User;
using Gmf.Marush.Care.Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace Gmf.Marush.Care.Services.Domain;

public class UserService(IStoreEvents integrationEvents, IUserRepository userRepository, JwtSettings jwtSettings, TimeProvider clock,
    ILogger<UserService> logger) : IUserService
{
    private readonly PasswordHasher<ExistingUser> _passwordHasher = new();

    public async Task<bool> Create(User user, CancellationToken cancellationToken)
    {
        try
        {
            var hashedPassword = _passwordHasher.HashPassword(new ExistingUser(user.Id, user.Username, user.Password), user.Password);
            var newUser = user.CloneWith(hashedPassword);
            await userRepository.Create(newUser, cancellationToken);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<(bool Failure, Guid UserId)> Validate(User given, CancellationToken cancellationToken)
    {
        var existingUser = await userRepository.FindUserBy(given.Username, cancellationToken);
        if (existingUser is not null &&
            _passwordHasher.VerifyHashedPassword(existingUser, existingUser.Password, given.Password) == PasswordVerificationResult.Success)
        {
            await userRepository.AuditAuthenticationOf(existingUser, given.RequestDetails, cancellationToken);
            return (false, existingUser.Id);
        }

        // A refused login answers 400, which the transaction filter does not commit, so the audit is published here.
        integrationEvents.Add(new UserAuthenticationFailure(given));
        await integrationEvents.Publish();
        return (true, Guid.Empty);
    }

    public string GenerateJwtToken(string username, Guid userId)
    {
        var claims = new List<Claim> { new(ClaimTypes.Name, username), new(JwtRegisteredClaimNames.Sub, userId.ToString()) };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtSettings.Issuer,
            audience: jwtSettings.Audience,
            claims: claims,
            expires: clock.GetUtcNow().UtcDateTime.AddMinutes(jwtSettings.TokenExpiryTime),
            signingCredentials: credentials
        );

        var result = new JwtSecurityTokenHandler().WriteToken(token);
        logger.LogInformation("Issuing token for user {Username}...", username);

        return result;
    }

    public Guid GetUserIdFrom(ClaimsIdentity identity)
    {
        var userIdClaim = identity.FindFirst(ClaimTypes.NameIdentifier);
        var userId = userIdClaim?.Value ?? throw new InvalidOperationException("User ID claim not found - token is malformed.");
        return Guid.Parse(userId);
    }
}
