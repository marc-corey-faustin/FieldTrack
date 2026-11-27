using FieldTrack.Api.Models;

namespace FieldTrack.Api.Tests;

// Unit tests for the status rules on WorkOrder. No database or web server needed.
public class WorkOrderTests
{
    private static WorkOrder NewOrder(int? technicianId = null) =>
        new() { Title = "Fix sink", Address = "123 Main St", TechnicianId = technicianId };

    [Fact]
    public void New_work_order_starts_open()
    {
        Assert.Equal(WorkOrderStatus.Open, NewOrder().Status);
    }

    [Fact]
    public void Cannot_skip_from_open_to_in_progress()
    {
        var order = NewOrder(technicianId: 1);

        var error = order.MoveTo(WorkOrderStatus.InProgress);

        Assert.NotNull(error);
        Assert.Equal(WorkOrderStatus.Open, order.Status);
    }

    [Fact]
    public void Assigned_needs_a_technician()
    {
        var order = NewOrder();

        var error = order.MoveTo(WorkOrderStatus.Assigned);

        Assert.NotNull(error);
        Assert.Equal(WorkOrderStatus.Open, order.Status);
    }

    [Fact]
    public void Full_lifecycle_sets_completed_time()
    {
        var order = NewOrder(technicianId: 1);

        Assert.Null(order.MoveTo(WorkOrderStatus.Assigned));
        Assert.Null(order.MoveTo(WorkOrderStatus.InProgress));
        Assert.Null(order.MoveTo(WorkOrderStatus.Completed));

        Assert.Equal(WorkOrderStatus.Completed, order.Status);
        Assert.NotNull(order.CompletedAt);
    }

    [Fact]
    public void Moving_back_to_open_clears_the_technician()
    {
        var order = NewOrder(technicianId: 1);
        order.MoveTo(WorkOrderStatus.Assigned);

        Assert.Null(order.MoveTo(WorkOrderStatus.Open));

        Assert.Null(order.TechnicianId);
    }

    [Theory]
    [InlineData(WorkOrderStatus.Assigned)]
    [InlineData(WorkOrderStatus.InProgress)]
    public void Active_work_order_cannot_lose_its_technician(WorkOrderStatus active)
    {
        var order = NewOrder(technicianId: 1);
        order.Status = active;

        var error = order.SetTechnician(null);

        Assert.NotNull(error);
        Assert.Equal(1, order.TechnicianId);
    }

    [Fact]
    public void Open_work_order_can_change_technician()
    {
        var order = NewOrder(technicianId: 1);

        Assert.Null(order.SetTechnician(2));

        Assert.Equal(2, order.TechnicianId);
    }

    [Theory]
    [InlineData(WorkOrderStatus.Completed)]
    [InlineData(WorkOrderStatus.Cancelled)]
    public void Final_statuses_cannot_move(WorkOrderStatus final)
    {
        var order = NewOrder(technicianId: 1);
        order.Status = final;

        foreach (var next in Enum.GetValues<WorkOrderStatus>())
            Assert.False(order.CanMoveTo(next));
    }
}
