using LoggingApi.Data;
using LoggingApi.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoggingApi.Controllers;

/// <summary>ActionLog ცხრილის ნახვა (ბოლო ჩანაწერები პირველი). საჭიროებს ავტორიზაციას.</summary>
[ApiController]
[Authorize]
[Route("api/action-logs")]
public class ActionLogsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ActionLogsController(AppDbContext db)
    {
        _db = db;
    }

    /// <param name="userId">ფილტრი მომხმარებლით (არასავალდებულო)</param>
    /// <param name="action">ფილტრი მოქმედებით: Create, Update, Delete, Login, LoginFailed</param>
    /// <param name="take">რამდენი ჩანაწერი (1-200)</param>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ActionLogResponse>>> Get(
        string? userId, string? action, int take = 50, CancellationToken ct = default)
    {
        var query = _db.ActionLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(userId))
            query = query.Where(a => a.UserId == userId);
        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(a => a.Action == action);

        var logs = await query
            .OrderByDescending(a => a.Timestamp).ThenByDescending(a => a.Id)
            .Take(Math.Clamp(take, 1, 200))
            .Select(a => new ActionLogResponse(a.Id, a.UserId, a.Action, a.EntityName, a.Description, a.Timestamp))
            .ToListAsync(ct);

        return Ok(logs);
    }
}
