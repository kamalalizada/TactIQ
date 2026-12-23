using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TactIQ.API;

public class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Tapılmadı"),
            InvalidOperationException => (StatusCodes.Status409Conflict, "Bu əməliyyat mümkün deyil"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Sorğu yanlışdır"),
            _ => (0, string.Empty)
        };

        if (status == 0)
            return false;

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(
            new ProblemDetails { Status = status, Title = title, Detail = exception.Message },
            cancellationToken);

        return true;
    }
}
