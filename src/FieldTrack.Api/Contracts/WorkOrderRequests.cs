using System.ComponentModel.DataAnnotations;
using FieldTrack.Api.Models;

namespace FieldTrack.Api.Contracts;

public record CreateWorkOrderRequest(
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [StringLength(2000)] string? Description,
    [Required, StringLength(300, MinimumLength = 1)] string Address);

public record UpdateWorkOrderRequest(
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [StringLength(2000)] string? Description,
    [Required, StringLength(300, MinimumLength = 1)] string Address,
    [StringLength(100)] string? AssignedTo);

public record ChangeStatusRequest([Required] WorkOrderStatus? Status);
