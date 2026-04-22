namespace LMS_StudyHub.Auth;

public static class ExpiredJwtCourseApiPaths
{
    public static bool IsPostCreate(HttpContext http) =>
        HttpMethods.IsPost(http.Request.Method) &&
        http.Request.Path.Equals("/api/Courses/create", StringComparison.OrdinalIgnoreCase);

    public static bool IsExpiredJwtReadPath(HttpContext http)
    {
        if (!HttpMethods.IsGet(http.Request.Method))
            return false;

        var path = http.Request.Path.Value ?? "";

        if (path.Equals("/api/Courses/get", StringComparison.OrdinalIgnoreCase))
            return true;

        if (path.StartsWith("/api/Courses/get/", StringComparison.OrdinalIgnoreCase))
        {
            var tail = path["/api/Courses/get/".Length..];
            return tail.Length > 0 && !tail.Contains('/') && int.TryParse(tail, out _);
        }

        const string prefix = "/api/Courses/";
        const string suffix = "/content";
        if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
            path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
        {
            var inner = path[prefix.Length..^suffix.Length];
            return !inner.Contains('/') && int.TryParse(inner, out _);
        }

        return false;
    }
}
