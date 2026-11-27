using System.ComponentModel.DataAnnotations;

namespace FieldTrack.Api.Contracts;

public record RegisterRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password);

public record LoginRequest([Required] string Email, [Required] string Password);

public record TokenResponse(string Token, DateTime ExpiresAt);
