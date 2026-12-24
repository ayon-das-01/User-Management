using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using UserManagement.Data;
using UserManagement.Models;

namespace UserManagement.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, ILogger<AuthController> logger) : ControllerBase
{
    private readonly PasswordHasher<User> _hasher = new();

    public record RegisterRequest(string Name, string Email, string Password);
    public record LoginRequest(string Email, string Password);

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req, CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(req.Name) ||
        string.IsNullOrWhiteSpace(req.Email) ||
        string.IsNullOrWhiteSpace(req.Password))
        {
            return BadRequest(new {message = "Name, email, and a non-empty password are required."});
        }

        var user = new User
        {
            Name = req.Name.Trim(),
            Email = req.Email.Trim().ToLowerInvariant(),
            Status = UserStatus.Unverified,
            VerificationToken = Guid.NewGuid().ToString("N")
        };
        user.PasswordHash = _hasher.HashPassword(user, req.Password);

        try
        {
            db.Users.Add(user);
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            return Conflict(new {message = "An account with this email is already exists."});
        }

        var verifyLink = $"{Request.Scheme}://{Request.Host}/api/auth/verify-email?token={user.VerificationToken}";
        _ = Task.Run(() =>
        logger.LogInformation("Verification email queued for {Email}: {Link}", user.Email, verifyLink));

        return Ok(new
        {
            message = "Registration successful! Use the verification link to activate your account.",
            verifyLink
        });
    }

    [HttpGet("verify-email")]
    public async Task<IActionResult> VerifyEmail([FromQuery] string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
        return BadRequest(new {message = "Invalid verification token."});

        var user = await db.Users.FirstOrDefaultAsync(u => u.VerificationToken == token, ct);
        if (user is null)
        return NotFound(new {message = "Verification link is invalid or already used."});

        if (user.Status == UserStatus.Unverified)
        {
            user.Status = UserStatus.Active;
        }
        user.VerificationToken = null;
        await db.SaveChangesAsync(ct);

        return Content(
            user.Status == UserStatus.Blocked
            ? "Email verified, but your account remains blocked."
            : "Email verified successfully. Your account is now active.",
            "text/plain");
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        var email = req.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null)
        return Unauthorized(new {messsage = "Invalid email or password."});

        if (user.Status == UserStatus.Blocked)
        return StatusCode(StatusCodes.Status403Forbidden,
        new {message = "Your account has been blocked."});
        
        var verify = _hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password ?? string.Empty);
        if (verify == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Invalid email or password." });

        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        return Ok(new
        {
            message = "Signed in successfully.",
            user = new { user.Id, user.Name, user.Email, Status = user.Status.ToString(), user.LastLoginAt }
        });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { message = "Signed out." });
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        Exception? current = ex;
        while (current is not null)
        {
            if (current is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
                return true;
            current = current.InnerException;
        }
        return false;
    }
}