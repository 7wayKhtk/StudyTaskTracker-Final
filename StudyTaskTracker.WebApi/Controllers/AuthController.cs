using Microsoft.AspNetCore.Mvc;
using StudyTaskTracker.WebApi.Dtos;
using StudyTaskTracker.WebApi.Services;

namespace StudyTaskTracker.WebApi.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AccountService accounts) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<RegisteredUserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public ActionResult<RegisteredUserResponse> Register(RegisterRequest request)
    {
        RegisteredUserResponse? registeredUser = accounts.Register(request.Username, request.Password);
        if (registeredUser is null)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "That username is already registered.");
        }

        return StatusCode(StatusCodes.Status201Created, registeredUser);
    }
}
