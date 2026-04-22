using Microsoft.Extensions.Configuration;

namespace LMS_StudyHub.Auth;

public class ExpiredJwtForCourseCreateMiddleware(RequestDelegate next, IConfiguration configuration)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var allowExpiredReads = configuration.GetValue("LMS:AllowExpiredJwtForCourseCreate", false);
        var tryAttachExpired =
            ExpiredJwtCourseApiPaths.IsPostCreate(context)
            || (allowExpiredReads && ExpiredJwtCourseApiPaths.IsExpiredJwtReadPath(context));

        if (tryAttachExpired && context.User.Identity?.IsAuthenticated != true)
        {
            var authHeader = context.Request.Headers.Authorization.ToString();
            if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                var token = authHeader["Bearer ".Length..].Trim();
                var principal = ExpiredJwtCourseCreateValidator.TryValidateWithoutLifetime(token, configuration);
                if (principal != null)
                    context.User = principal;
            }
        }

        await next(context);
    }
}
