namespace FieldTrack.Api.Models;

public class Technician
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Phone { get; set; }
}
