using LoggingApi.Dtos;
using LoggingApi.Models;
using LoggingApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace LoggingApi.Controllers;

/// <summary>ავტორიზაცია: აბრუნებს JWT ტოკენს. წარმატებული და წარუმატებელი ცდა იწერება ActionLog-ში.</summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IActionLogService _actionLog;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService auth, IActionLogService actionLog, ILogger<AuthController> logger)
    {
        _auth = auth;
        _actionLog = actionLog;
        _logger = logger;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var result = _auth.Login(request);
        if (result is null)
        {
            // პაროლს ლოგში არასდროს ვწერთ
            _logger.LogWarning("Failed login attempt for {UserName}", request.UserName);
            await _actionLog.LogAsync(ActionTypes.LoginFailed, "User", "Invalid user name or password", request.UserName, ct);
            return Unauthorized(new ProblemDetails { Title = "არასწორი მომხმარებელი ან პაროლი", Status = 401 });
        }

        await _actionLog.LogAsync(ActionTypes.Login, "User", "User logged in", result.UserName, ct);
        return Ok(result);
    }
}
