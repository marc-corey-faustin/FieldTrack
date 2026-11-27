using FieldTrack.Api.Models;

namespace FieldTrack.Api.Tests;

// Unit tests for the status rules on WorkOrder. No database or web server needed.
public class WorkOrderTests
{
    private static WorkOrder NewOrder(string? assignedTo = null) =>
        new() { Title = "Fix sink", Address = "123 Main St", AssignedTo = assignedTo };

    [Fact]
    public void New_work_order_starts_open()
    {
        Assert.Equal(WorkOrderStatus.Open, NewOrder().Status);
    }

    [Fact]
    public void Cannot_skip_from_open_to_in_progress()
    {
        var order = NewOrder("Jordan");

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
        var order = NewOrder("Jordan");

        Assert.Null(order.MoveTo(WorkOrderStatus.Assigned));
        Assert.Null(order.MoveTo(WorkOrderStatus.InProgress));
        Assert.Null(order.MoveTo(WorkOrderStatus.Completed));

        Assert.Equal(WorkOrderStatus.Completed, order.Status);
        Assert.NotNull(order.CompletedAt);
    }

    [Fact]
    public void Moving_back_to_open_clears_the_technician()
    {
        var order = NewOrder("Jordan");
        order.MoveTo(WorkOrderStatus.Assigned);

        Assert.Null(order.MoveTo(WorkOrderStatus.Open));

        Assert.Null(order.AssignedTo);
    }

    [Theory]
    [InlineData(WorkOrderStatus.Completed)]
    [InlineData(WorkOrderStatus.Cancelled)]
    public void Final_statuses_cannot_move(WorkOrderStatus final)
    {
        var order = NewOrder("Jordan");
        order.Status = final;

        foreach (var next in Enum.GetValues<WorkOrderStatus>())
            Assert.False(order.CanMoveTo(next));
    }
}
