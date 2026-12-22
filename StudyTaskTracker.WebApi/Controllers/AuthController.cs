using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyTaskTracker.WebApi.Dtos;
using StudyTaskTracker.WebApi.Services;

namespace StudyTaskTracker.WebApi.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(AccountService accounts) : ControllerBase
{
    [HttpPost("register")]
    [EndpointSummary("Create an account with a unique username")]
    [EndpointDescription("Use 3–30 letters A–Z, digits, dots, underscores or hyphens, and a password of 8–128 characters. Log in after registration.")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public ActionResult<AccountResponse> Register(CredentialsRequest request)
    {
        AccountResponse? registeredUser = accounts.Register(request.Username, request.Password);
        if (registeredUser is null)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "That username is already registered.");
        }

        return StatusCode(StatusCodes.Status201Created, registeredUser);
    }

    [HttpPost("login")]
    [EndpointSummary("Sign in for one hour")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountResponse>> Login(CredentialsRequest request)
    {
        AccountResponse? account = accounts.Login(request.Username, request.Password);
        if (account is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid username or password.");
        }

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, account.Id.ToString(CultureInfo.InvariantCulture)),
            new Claim(ClaimTypes.Name, account.Username)
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));

        return Ok(account);
    }

    [Authorize]
    [HttpPost("logout")]
    [EndpointSummary("Clear this browser's session cookie")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    [EndpointSummary("Show the signed-in account")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<AccountResponse> Me()
    {
        string? username = User.Identity?.Name;
        if (username is null || !int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier), CultureInfo.InvariantCulture, out int id))
        {
            return Unauthorized();
        }

        return Ok(new AccountResponse(id, username));
    }
}
