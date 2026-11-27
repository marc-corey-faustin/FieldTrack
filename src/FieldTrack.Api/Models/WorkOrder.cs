namespace FieldTrack.Api.Models;

public enum WorkOrderStatus
{
    Open,
    Assigned,
    InProgress,
    Completed,
    Cancelled
}

public class WorkOrder
{
    // Which status a work order is allowed to move to from each status.
    // Completed and Cancelled are final, so they have no next steps.
    private static readonly Dictionary<WorkOrderStatus, WorkOrderStatus[]> AllowedMoves = new()
    {
        [WorkOrderStatus.Open] = [WorkOrderStatus.Assigned, WorkOrderStatus.Cancelled],
        [WorkOrderStatus.Assigned] = [WorkOrderStatus.InProgress, WorkOrderStatus.Open, WorkOrderStatus.Cancelled],
        [WorkOrderStatus.InProgress] = [WorkOrderStatus.Completed, WorkOrderStatus.Cancelled],
        [WorkOrderStatus.Completed] = [],
        [WorkOrderStatus.Cancelled] = []
    };

    public int Id { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public required string Address { get; set; }
    public int? TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }

    // Returns an error message, or null if the technician was set.
    public string? SetTechnician(int? technicianId)
    {
        if (technicianId is null && Status is WorkOrderStatus.Assigned or WorkOrderStatus.InProgress)
            return $"A work order that is {Status} needs a technician. Move it back to Open first.";

        if (technicianId != TechnicianId)
            Technician = null;

        TechnicianId = technicianId;
        return null;
    }

    public bool CanMoveTo(WorkOrderStatus next) => AllowedMoves[Status].Contains(next);

    // Returns an error message, or null if the move worked.
    public string? MoveTo(WorkOrderStatus next)
    {
        if (!CanMoveTo(next))
            return $"Can't move a work order from {Status} to {next}.";

        if (next == WorkOrderStatus.Assigned && TechnicianId is null)
            return "Assign a technician before marking a work order Assigned.";

        if (next == WorkOrderStatus.Open)
        {
            TechnicianId = null;
            Technician = null;
        }

        if (next == WorkOrderStatus.Completed)
            CompletedAt = DateTime.UtcNow;

        Status = next;
        return null;
    }
}
