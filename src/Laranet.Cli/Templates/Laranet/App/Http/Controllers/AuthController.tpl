using System.Security.Claims;
using {{RootNamespace}}.Config;
using {{RootNamespace}}.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace {{RootNamespace}}.App.Http.Controllers;

/// <summary>
/// Registration and login. Identity owns credential storage and verification;
/// this controller only translates its results into a token.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public sealed class AuthController(
    UserManager<User> users,
    JwtTokenService tokens,
    IConfiguration configuration,
    ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>Creates an account and returns its access token.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        if (!configuration.GetValue("Auth:RegistrationEnabled", false))
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                AuthProblem(
                    "Registration is disabled",
                    "auth.registration_disabled",
                    StatusCodes.Status403Forbidden));
        }

        var user = new User
        {
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true,
        };

        var result = await users.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            return StatusCode(
                StatusCodes.Status400BadRequest,
                AuthProblem(
                    "The account could not be created",
                    "auth.registration_failed",
                    StatusCodes.Status400BadRequest,
                    string.Join("; ", result.Errors.Select(error => error.Description))));
        }

        logger.LogInformation("Registered user {Email}", request.Email);

        return Ok(Issue(user));
    }

    /// <summary>Returns an access token for valid credentials.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(request.Email);

        if (user is null ||
            !await users.CheckPasswordAsync(user, request.Password))
        {
            // Deliberately identical whether the account exists or the password is
            // wrong: the response must not reveal which one it was.
            return StatusCode(
                StatusCodes.Status401Unauthorized,
                AuthProblem(
                    "Invalid credentials",
                    "auth.invalid_credentials",
                    StatusCodes.Status401Unauthorized));
        }

        await users.ResetAccessFailedCountAsync(user);

        logger.LogInformation("Logged in {Email}", request.Email);

        return Ok(Issue(user));
    }

    private object Issue(User user)
    {
        var (token, expires) = tokens.Create(user.Id, [
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Email, user.Email ?? user.UserName ?? string.Empty),
            new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
        ]);

        return new TokenResponse(token, expires);
    }

    /// <summary>
    /// Builds an RFC 7807 body carrying a stable machine-readable <c>code</c>, which
    /// <c>ControllerBase.Problem</c> cannot express.
    /// </summary>
    private static ProblemDetails AuthProblem(
        string title,
        string code,
        int status,
        string? detail = null) =>
        new()
        {
            Type = "about:blank",
            Title = title,
            Detail = detail,
            Status = status,
            Extensions = { ["code"] = code },
        };

    /// <summary>Registration payload.</summary>
    public sealed record RegisterRequest(string Email, string Password);

    /// <summary>Login payload.</summary>
    public sealed record LoginRequest(string Email, string Password);

    /// <summary>Returned by register and login.</summary>
    public sealed record TokenResponse(string AccessToken, DateTimeOffset ExpiresAt);
}
