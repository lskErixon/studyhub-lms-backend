using BusinessLogic.DTO;
using BusinessLogic.Services.AuthService;
using Microsoft.AspNetCore.Mvc;

namespace LMS_StudyHub.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register/start")]
    public async Task<IActionResult> StartRegistration([FromBody] StartRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            await authService.StartRegistrationAsync(request, cancellationToken);
            return Ok(new { message = "Verification code sent to your email." });
        }
        catch (InvalidOperationException e)
        {
            return BadRequest(new { error = e.Message });
        }
        catch (Exception e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    [HttpPost("register/complete")]
    public async Task<IActionResult> CompleteRegistration([FromBody] CompleteRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var token = await authService.CompleteRegistrationAsync(request, cancellationToken);
            return Ok(token);
        }
        catch (InvalidOperationException e)
        {
            return BadRequest(new { error = e.Message });
        }
        catch (Exception e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            var userToken = await authService.Login(request);
            return Ok(userToken);
        }
        catch (Exception e)
        {
            return Unauthorized(new { error = e.Message });
        }
    }

    [HttpPost("google-auth")]
    public async Task<IActionResult> GoogleAuth([FromBody] GoogleRequest? request)
    {
        if (request is null)
            return BadRequest(new { error = "Request body is required." });

        try
        {
            var userToken = await authService.GoogleLogin(request);
            return Ok(userToken);
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { error = e.Message });
        }
        catch (Exception e)
        {
            return Unauthorized(new { error = e.Message });
        }
    }
}
