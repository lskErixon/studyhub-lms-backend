using System.Security.Claims;
using BusinessLogic.DTO;
using BusinessLogic.Services.CourseContentService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS_StudyHub.Controllers;

[ApiController]
[Route("api/Courses/{courseId:int}")]
[Authorize]
public class CourseContentController(ICourseContentService courseContentService) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.Parse(User.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);

    [HttpGet("content")]
    public async Task<IActionResult> GetContent([FromRoute] int courseId)
    {
        try
        {
            var result = await courseContentService.GetCourseContentAsync(courseId, CurrentUserId);
            return Ok(result);
        }
        catch (Exception e)
        {
            return MapContentError(e);
        }
    }

    [HttpPost("sections")]
    [Authorize(Roles = "MENTOR")]
    public async Task<IActionResult> CreateSection([FromRoute] int courseId, [FromBody] CreateSectionDto dto)
    {
        try
        {
            var id = await courseContentService.CreateSectionAsync(courseId, CurrentUserId, dto);
            return Ok(new { id });
        }
        catch (Exception e)
        {
            return MapContentError(e);
        }
    }

    [HttpPut("sections/reorder")]
    [Authorize(Roles = "MENTOR")]
    public async Task<IActionResult> ReorderSections([FromRoute] int courseId, [FromBody] ReorderSectionsDto dto)
    {
        try
        {
            await courseContentService.ReorderSectionsAsync(courseId, CurrentUserId, dto);
            return Ok();
        }
        catch (Exception e)
        {
            return MapContentError(e);
        }
    }

    [HttpPut("sections/{sectionId:int}")]
    [Authorize(Roles = "MENTOR")]
    public async Task<IActionResult> UpdateSection([FromRoute] int courseId, [FromRoute] int sectionId,
        [FromBody] UpdateSectionDto dto)
    {
        try
        {
            await courseContentService.UpdateSectionAsync(courseId, sectionId, CurrentUserId, dto);
            return Ok();
        }
        catch (Exception e)
        {
            return MapContentError(e);
        }
    }

    [HttpDelete("sections/{sectionId:int}")]
    [Authorize(Roles = "MENTOR")]
    public async Task<IActionResult> DeleteSection([FromRoute] int courseId, [FromRoute] int sectionId)
    {
        try
        {
            await courseContentService.DeleteSectionAsync(courseId, sectionId, CurrentUserId);
            return Ok();
        }
        catch (Exception e)
        {
            return MapContentError(e);
        }
    }

    [HttpPost("sections/{sectionId:int}/items")]
    [Authorize(Roles = "MENTOR")]
    public async Task<IActionResult> CreateItem([FromRoute] int courseId, [FromRoute] int sectionId,
        [FromBody] CreateCourseItemDto dto)
    {
        try
        {
            var id = await courseContentService.CreateItemAsync(courseId, sectionId, CurrentUserId, dto);
            return Ok(new { id });
        }
        catch (Exception e)
        {
            return MapContentError(e);
        }
    }

    [HttpPut("sections/{sectionId:int}/items/{itemId:int}")]
    [Authorize(Roles = "MENTOR")]
    public async Task<IActionResult> UpdateItem([FromRoute] int courseId, [FromRoute] int sectionId,
        [FromRoute] int itemId, [FromBody] UpdateCourseItemDto dto)
    {
        try
        {
            await courseContentService.UpdateItemAsync(courseId, sectionId, itemId, CurrentUserId, dto);
            return Ok();
        }
        catch (Exception e)
        {
            return MapContentError(e);
        }
    }

    [HttpDelete("sections/{sectionId:int}/items/{itemId:int}")]
    [Authorize(Roles = "MENTOR")]
    public async Task<IActionResult> DeleteItem([FromRoute] int courseId, [FromRoute] int sectionId,
        [FromRoute] int itemId)
    {
        try
        {
            await courseContentService.DeleteItemAsync(courseId, sectionId, itemId, CurrentUserId);
            return Ok();
        }
        catch (Exception e)
        {
            return MapContentError(e);
        }
    }

    private IActionResult MapContentError(Exception e)
    {
        var msg = e.Message;
        if (msg.Contains("Only a mentor", StringComparison.Ordinal) ||
            msg.Contains("only modify your own", StringComparison.OrdinalIgnoreCase))
            return StatusCode(StatusCodes.Status403Forbidden, new { error = msg });

        if (msg.Contains("not found", StringComparison.OrdinalIgnoreCase))
            return NotFound(new { error = msg });

        if (msg.Contains("Section list must", StringComparison.Ordinal))
            return BadRequest(new { error = msg });

        return BadRequest(new { error = msg });
    }
}
