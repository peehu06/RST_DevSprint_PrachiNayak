using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Api.Middleware;

public static class ProblemDetailsResponse
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static Task WriteAsync(
        HttpContext context,
        int status,
        string title,
        string detail,
        CancellationToken cancellationToken)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json; charset=utf-8";

        var problem = new ProblemDetails
        {
            Type = "about:blank",
            Title = title,
            Status = status,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;
        return JsonSerializer.SerializeAsync(context.Response.Body, problem, JsonOptions, cancellationToken);
    }
}
