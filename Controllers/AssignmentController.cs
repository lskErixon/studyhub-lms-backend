using System.Security.Claims;
using BusinessLogic.DTO;
using BusinessLogic.Options;
using BusinessLogic.Services.AssignmentService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS_StudyHub.Controllers;

[ApiController]
[Route("api/Courses/{courseId:int}/sections/{sectionId:int}/items/{itemId:int}/assignment")]
[Authorize]
public class AssignmentController(IAssignmentService assignmentService) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.Parse(User.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);

    [HttpGet]
    public async Task<IActionResult> GetAssignment([FromRoute] int courseId, [FromRoute] int sectionId,
        [FromRoute] int itemId)
    {
        try
        {
            var result =
                await assignmentService.GetAssignmentDetailAsync(courseId, sectionId, itemId, CurrentUserId);
            return Ok(result);
        }
        catch (Exception e)
        {
            return MapAssignmentError(e);
        }
    }

    [HttpGet("submissions")]
    [Authorize(Roles = "MENTOR")]
    public async Task<IActionResult> ListSubmissions([FromRoute] int courseId, [FromRoute] int sectionId,
        [FromRoute] int itemId)
    {
        try
        {
            var result = await assignmentService.ListSubmissionsForMentorAsync(courseId, sectionId, itemId,
                CurrentUserId);
            return Ok(result);
        }
        catch (Exception e)
        {
            return MapAssignmentError(e);
        }
    }

    [HttpPost("files")]
    [Authorize(Roles = "STUDENT")]
    [RequestSizeLimit(AssignmentStorageOptions.DefaultMaxUploadBytes)]
    public async Task<IActionResult> UploadFile([FromRoute] int courseId, [FromRoute] int sectionId,
        [FromRoute] int itemId, [FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "No file uploaded." });

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await assignmentService.AddFileAsync(courseId, sectionId, itemId, CurrentUserId, stream,
                file.FileName, file.ContentType, file.Length, cancellationToken);
            return Ok(result);
        }
        catch (Exception e)
        {
            return MapAssignmentError(e);
        }
    }

    [HttpDelete("files/{fileId:int}")]
    [Authorize(Roles = "STUDENT")]
    public async Task<IActionResult> DeleteFile([FromRoute] int courseId, [FromRoute] int sectionId,
        [FromRoute] int itemId, [FromRoute] int fileId)
    {
        try
        {
            await assignmentService.DeleteFileAsync(courseId, sectionId, itemId, CurrentUserId, fileId);
            return Ok();
        }
        catch (Exception e)
        {
            return MapAssignmentError(e);
        }
    }

    [HttpPut("draft")]
    [Authorize(Roles = "STUDENT")]
    public async Task<IActionResult> SaveDraft([FromRoute] int courseId, [FromRoute] int sectionId,
        [FromRoute] int itemId, [FromBody] SaveAssignmentDraftDto dto)
    {
        try
        {
            await assignmentService.SaveDraftAsync(courseId, sectionId, itemId, CurrentUserId, dto);
            return Ok();
        }
        catch (Exception e)
        {
            return MapAssignmentError(e);
        }
    }

    [HttpPost("submit")]
    [Authorize(Roles = "STUDENT")]
    public async Task<IActionResult> Submit([FromRoute] int courseId, [FromRoute] int sectionId,
        [FromRoute] int itemId, [FromBody] SubmitAssignmentDto dto)
    {
        try
        {
            await assignmentService.SubmitAsync(courseId, sectionId, itemId, CurrentUserId, dto);
            return Ok();
        }
        catch (Exception e)
        {
            return MapAssignmentError(e);
        }
    }

    [HttpPut("submissions/{studentUserId:guid}/grade")]
    [Authorize(Roles = "MENTOR")]
    public async Task<IActionResult> GradeSubmission([FromRoute] int courseId, [FromRoute] int sectionId,
        [FromRoute] int itemId, [FromRoute] Guid studentUserId, [FromBody] GradeAssignmentSubmissionDto dto)
    {
        try
        {
            await assignmentService.GradeSubmissionAsync(courseId, sectionId, itemId, CurrentUserId, studentUserId,
                dto);
            return Ok();
        }
        catch (Exception e)
        {
            return MapAssignmentError(e);
        }
    }

    [HttpGet("files/{fileId:int}/download")]
    public async Task<IActionResult> DownloadFile([FromRoute] int courseId, [FromRoute] int sectionId,
        [FromRoute] int itemId, [FromRoute] int fileId, CancellationToken cancellationToken)
    {
        try
        {
            var (stream, originalName, contentType) =
                await assignmentService.DownloadFileAsync(courseId, sectionId, itemId, CurrentUserId, fileId,
                    cancellationToken);
            return File(stream, contentType ?? "application/octet-stream", originalName);
        }
        catch (Exception e)
        {
            return MapAssignmentError(e);
        }
    }

    private IActionResult MapAssignmentError(Exception e)
    {
        var msg = e.Message;
        if (msg.Contains("Only a mentor", StringComparison.Ordinal) ||
            msg.Contains("Only students", StringComparison.Ordinal) ||
            msg.Contains("your own courses", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("Access denied", StringComparison.OrdinalIgnoreCase))
            return StatusCode(StatusCodes.Status403Forbidden, new { error = msg });

        if (msg.Contains("not found", StringComparison.OrdinalIgnoreCase))
            return NotFound(new { error = msg });

        return BadRequest(new { error = msg });
    }
}
