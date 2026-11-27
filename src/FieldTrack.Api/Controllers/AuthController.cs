using FieldTrack.Api.Auth;
using FieldTrack.Api.Contracts;
using FieldTrack.Api.Data;
using FieldTrack.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FieldTrack.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(FieldTrackDbContext db, TokenService tokens) : ControllerBase
{
    private static readonly PasswordHasher<User> Hasher = new();

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email))
            return Problem(detail: "That email is already registered.", statusCode: StatusCodes.Status409Conflict);

        var user = new User { Email = email };
        user.PasswordHash = Hasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPost("login")]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // Same answer for a wrong email and a wrong password, so nobody can test which emails exist.
        if (user is null || Hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Problem(detail: "Wrong email or password.", statusCode: StatusCodes.Status401Unauthorized);

        var (token, expiresAt) = tokens.CreateToken(user);
        return new TokenResponse(token, expiresAt);
    }
}
