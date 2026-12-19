using Microsoft.AspNetCore.Mvc;

namespace LoggingApi.Middleware;

// ყველა დაუჭერელ შეცდომას (Exception) იჭერს, წერს ლოგში Error დონით
// (stack trace-ით, Seq-ში წითლად ჩანს) და კლიენტს უბრუნებს 500-ს ProblemDetails ფორმატით.
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception on {RequestMethod} {RequestPath}",
                context.Request.Method, context.Request.Path);

            if (context.Response.HasStarted)
                throw;

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "სერვერის შეცდომა",
                Detail = "მოხდა მოულოდნელი შეცდომა. დეტალები ჩაწერილია ლოგში.",
                Instance = context.Request.Path
            }, options: null, contentType: "application/problem+json");
        }
    }
}
