using BusinessLogic.Services.AssignmentService;

namespace LMS_StudyHub;

public sealed class ContentRootPathAccessor(IWebHostEnvironment environment) : IContentRootPathAccessor
{
    public string ContentRootPath => environment.ContentRootPath;
}
