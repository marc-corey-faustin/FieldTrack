using System.ComponentModel.DataAnnotations;

namespace FieldTrack.Api.Contracts;

public record CreateTechnicianRequest(
    [Required, StringLength(100, MinimumLength = 1)] string Name,
    [StringLength(30)] string? Phone);
