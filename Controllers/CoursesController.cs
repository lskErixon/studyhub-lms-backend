using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BusinessLogic.DTO;
using BusinessLogic.Services.CourseContentService;
using BusinessLogic.Services.CourseService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace LMS_StudyHub.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CoursesController(
    ICourseService courseService,
    ICourseContentService courseContentService,
    IConfiguration configuration)
    : ControllerBase
{
    [HttpPost("create")]
    [AllowAnonymous]
    public async Task<IActionResult> CreateCourse([FromBody] CreateCourseDTO createCourseDTO)
    {
        Guid userId;
        if (User.Identity?.IsAuthenticated == true)
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "MENTOR")
                return StatusCode(StatusCodes.Status403Forbidden, new { error = "Only mentors can create courses." });

            var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (string.IsNullOrEmpty(userIdText))
                return Unauthorized(new { error = "Token is missing a user id claim." });

            userId = Guid.Parse(userIdText);
        }
        else
        {
            if (!configuration.GetValue("LMS:AllowAnonymousCourseCreateWithClientUserId", false))
                return Unauthorized(new { error = "Authentication required." });

            if (!createCourseDTO.CreatorUserId.HasValue)
                return BadRequest(new { error = "CreatorUserId is required when creating a course without a token." });

            userId = createCourseDTO.CreatorUserId.Value;
        }

        try
        {
            await courseService.CreateCourseAsync(createCourseDTO, userId);

            return Ok("Course created successfully");
        }
        catch (Exception e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    [HttpPost("join")]
    public async Task<IActionResult> JoinCourse([FromBody] JoinCourseDto dto)
    {
        try
        {
            var userId = Guid.Parse(User.Claims.First(u => u.Type == ClaimTypes.NameIdentifier).Value);
            await courseService.JoinCourseByCodeAsync(dto.CourseCode, userId);
            return Ok("Joined course successfully");
        }
        catch (Exception e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    [HttpPost("{courseId:int}/invite-by-email")]
    [Authorize(Roles = "MENTOR")]
    public async Task<IActionResult> InviteStudentByEmail([FromRoute] int courseId,
        [FromBody] InviteStudentByEmailDto dto)
    {
        try
        {
            var userId = Guid.Parse(User.Claims.First(u => u.Type == ClaimTypes.NameIdentifier).Value);
            await courseService.InviteStudentByEmailAsync(courseId, dto.Email, userId);
            return Ok("Student added to the course");
        }
        catch (Exception e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    [HttpGet("get")]
    public async Task<IActionResult> GetAllUserCourses()
    {
        try
        {
            var userId = Guid.Parse(User.Claims.First(u => u.Type == ClaimTypes.NameIdentifier).Value);
            var result = await courseService.GetAllUserCoursesAsync(userId);
            return Ok(result);
        }
        catch (Exception e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    [HttpGet("get/{courseId:int}")]
    public async Task<IActionResult> GetUserCourse([FromRoute] int courseId)
    {
        try
        {
            var userId = Guid.Parse(User.Claims.First(u => u.Type == ClaimTypes.NameIdentifier).Value);
            var result = await courseService.GetCourseByUserIdAsync(courseId, userId);
            return Ok(result);
        }
        catch (Exception e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    [HttpPut("{courseId:int}")]
    [Authorize(Roles = "MENTOR")]
    public async Task<IActionResult> UpdateCourse([FromRoute] int courseId, [FromBody] UpdateCourseDto dto)
    {
        try
        {
            var userId = Guid.Parse(User.Claims.First(u => u.Type == ClaimTypes.NameIdentifier).Value);
            await courseContentService.UpdateCourseAsync(courseId, userId, dto);
            return Ok();
        }
        catch (Exception e)
        {
            return MapUpdateCourseError(e);
        }
    }

    [HttpDelete("{courseId:int}")]
    [Authorize(Roles = "MENTOR")]
    public async Task<IActionResult> DeleteCourse([FromRoute] int courseId)
    {
        try
        {
            var userId = Guid.Parse(User.Claims.First(u => u.Type == ClaimTypes.NameIdentifier).Value);
            await courseService.DeleteCourseAsync(courseId, userId);
            return Ok("Course deleted successfully");
        }
        catch (Exception e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    private IActionResult MapUpdateCourseError(Exception e)
    {
        var msg = e.Message;
        if (msg.Contains("Only a mentor", StringComparison.Ordinal) ||
            msg.Contains("only modify your own", StringComparison.OrdinalIgnoreCase))
            return StatusCode(StatusCodes.Status403Forbidden, new { error = msg });

        if (msg.Contains("not found", StringComparison.OrdinalIgnoreCase))
            return NotFound(new { error = msg });

        return BadRequest(new { error = msg });
    }
}
