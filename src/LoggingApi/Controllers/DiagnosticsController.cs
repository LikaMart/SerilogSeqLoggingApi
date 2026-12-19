using Microsoft.AspNetCore.Mvc;

namespace LoggingApi.Controllers;

/// <summary>სატესტო endpoint-ები ლოგირების შესამოწმებლად.</summary>
[ApiController]
[Route("api/[controller]")]
public class DiagnosticsController : ControllerBase
{
    private readonly ILogger<DiagnosticsController> _logger;

    public DiagnosticsController(ILogger<DiagnosticsController> logger)
    {
        _logger = logger;
    }

    /// <summary>ისვრის შეცდომას: Seq-ში უნდა გამოჩნდეს Error დონის ლოგი stack trace-ით, პასუხი 500.</summary>
    [HttpGet("error")]
    public IActionResult ThrowError()
    {
        _logger.LogInformation("About to throw a test exception");
        throw new InvalidOperationException("ეს არის სატესტო შეცდომა ლოგირების შესამოწმებლად");
    }

    /// <summary>წერს ლოგს ყველა დონეზე (Debug, Information, Warning, Error).</summary>
    [HttpGet("levels")]
    public IActionResult LogLevels()
    {
        _logger.LogDebug("Debug message");
        _logger.LogInformation("Information message with {Number}", 42);
        _logger.LogWarning("Warning message");
        _logger.LogError("Error message without exception");
        return Ok(new { message = "ლოგები ჩაიწერა, ნახე Seq-ში" });
    }
}
