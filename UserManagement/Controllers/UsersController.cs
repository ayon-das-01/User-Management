using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserManagement.Data;
using UserManagement.Models;

namespace UserManagement.Controllers;

[Authorize]
[ApiController]
[Route("api/users")]
public class UsersController(AppDbContext db) : ControllerBase
{
    public record BulkIdsRequest(List<Guid> Ids);
    
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var users = await db.Users
        .AsNoTracking()
        .OrderByDescending(u => u.LastLoginAt)
        .ThenByDescending(u => u.RegisteredAt)
        .Select(u => new
        {
            u.Id,
            u.Name,
            u.Email,
            u.LastLoginAt,
            Status = u.Status.ToString()
        }).ToListAsync();

        return Ok(users);
    }

    [HttpPost("block")]
    public async Task<IActionResult> Block([FromBody] BulkIdsRequest req, CancellationToken ct)
    {
        if (req.Ids is not { Count: > 0})
        return BadRequest(new {message = "Select at least one user."});

        var count = await db.Users
        .Where(u => req.Ids.Contains(u.Id))
        .ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, UserStatus.Blocked), ct);

        var currentId = GetCurrentUserId();
        var selfBlocked = currentId.HasValue && req.Ids.Contains(currentId.Value);
        if (selfBlocked)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }

        return Ok(new
        {
            message = $"Blocked {count} user(s).",
            redirectToLogin = selfBlocked
        });
    }

    [HttpPost("unblock")]
    public async Task<IActionResult> Unblock([FromBody] BulkIdsRequest req, CancellationToken ct)
    {
        if (req.Ids is not { Count: > 0 })
            return BadRequest(new { message = "Select at least one user." });

        var count = await db.Users
            .Where(u => req.Ids.Contains(u.Id) && u.Status == UserStatus.Blocked)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, UserStatus.Active), ct);

        return Ok(new { message = $"Unblocked {count} user(s)." });
    }

    [HttpPost("delete")]
    public async Task<IActionResult> Delete([FromBody] BulkIdsRequest req, CancellationToken ct)
    {
        if (req.Ids is not { Count: > 0 })
            return BadRequest(new { message = "Select at least one user." });

        var count = await db.Users
            .Where(u => req.Ids.Contains(u.Id))
            .ExecuteDeleteAsync(ct);

        var currentId = GetCurrentUserId();
        var selfDeleted = currentId.HasValue && req.Ids.Contains(currentId.Value);
        if (selfDeleted)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }

        return Ok(new
        {
            message = $"Deleted {count} user(s).",
            redirectToLogin = selfDeleted
        });
    }

    [HttpPost("delete-unverified")]
    public async Task<IActionResult> DeleteUnverified(CancellationToken ct)
    {
        var count = await db.Users
            .Where(u => u.Status == UserStatus.Unverified)
            .ExecuteDeleteAsync(ct);

        return Ok(new { message = $"Deleted {count} unverified user(s)." });
    }

    private Guid? GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var id) ? id : null;
    }
}