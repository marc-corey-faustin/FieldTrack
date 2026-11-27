namespace FieldTrack.Api.Models;

public class User
{
    public int Id { get; set; }
    public required string Email { get; set; }
    // Only the hash is stored, never the password itself.
    public string PasswordHash { get; set; } = "";
}
