using System.Security.Claims;
using LoggingApi.Data;
using LoggingApi.Models;

namespace LoggingApi.Services;

public interface IActionLogService
{
    // userId თუ არ გადავეცით, ავიღებთ ავტორიზებული მომხმარებლიდან (JWT)
    Task LogAsync(string action, string entityName, string? description, string? userId = null, CancellationToken ct = default);
}

// მოქმედებას ინახავს ActionLog ცხრილში და ამავე დროს წერს Serilog-ში (ანუ Seq-შიც ჩანს)
public class ActionLogService : IActionLogService
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<ActionLogService> _logger;

    public ActionLogService(AppDbContext db, IHttpContextAccessor http, ILogger<ActionLogService> logger)
    {
        _db = db;
        _http = http;
        _logger = logger;
    }

    public async Task LogAsync(string action, string entityName, string? description, string? userId = null, CancellationToken ct = default)
    {
        userId ??= _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";

        var entry = new ActionLog
        {
            UserId = userId,
            Action = action,
            EntityName = entityName,
            Description = description,
            Timestamp = DateTime.UtcNow
        };

        _db.ActionLogs.Add(entry);
        await _db.SaveChangesAsync(ct);

        // სტრუქტურირებული ლოგი: Seq-ში შეიძლება ფილტრი, მაგ. Action = 'Delete'
        _logger.LogInformation("User {UserId} performed {Action} on {EntityName}: {Description}",
            userId, action, entityName, description);
    }
}
