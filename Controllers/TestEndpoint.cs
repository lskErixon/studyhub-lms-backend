using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS_StudyHub.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TestEndpoint : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult> Get()
    {
        return Ok(new { message = "You are logged in" });
    }
}