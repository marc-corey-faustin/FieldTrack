using FieldTrack.Api.Contracts;
using FieldTrack.Api.Data;
using FieldTrack.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FieldTrack.Api.Controllers;

[ApiController]
[Route("api/work-orders")]
public class WorkOrdersController(FieldTrackDbContext db) : ControllerBase
{
    // GET api/work-orders?status=Open
    [HttpGet]
    public async Task<List<WorkOrder>> GetAll([FromQuery] WorkOrderStatus? status)
    {
        var query = db.WorkOrders.AsNoTracking();
        if (status is not null)
            query = query.Where(w => w.Status == status);

        return await query.OrderBy(w => w.Id).ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WorkOrder>> GetById(int id)
    {
        var workOrder = await db.WorkOrders.FindAsync(id);
        return workOrder is null ? NotFound() : workOrder;
    }

    [HttpPost]
    public async Task<ActionResult<WorkOrder>> Create(CreateWorkOrderRequest request)
    {
        var workOrder = new WorkOrder
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Address = request.Address.Trim()
        };

        db.WorkOrders.Add(workOrder);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = workOrder.Id }, workOrder);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<WorkOrder>> Update(int id, UpdateWorkOrderRequest request)
    {
        var workOrder = await db.WorkOrders.FindAsync(id);
        if (workOrder is null)
            return NotFound();

        if (workOrder.Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled)
            return Problem(detail: $"Work order {id} is {workOrder.Status} and can't be edited.", statusCode: StatusCodes.Status409Conflict);

        workOrder.Title = request.Title.Trim();
        workOrder.Description = request.Description?.Trim();
        workOrder.Address = request.Address.Trim();
        workOrder.AssignedTo = string.IsNullOrWhiteSpace(request.AssignedTo) ? null : request.AssignedTo.Trim();

        await db.SaveChangesAsync();
        return workOrder;
    }

    // PATCH api/work-orders/5/status  { "status": "InProgress" }
    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<WorkOrder>> ChangeStatus(int id, ChangeStatusRequest request)
    {
        var workOrder = await db.WorkOrders.FindAsync(id);
        if (workOrder is null)
            return NotFound();

        var error = workOrder.MoveTo(request.Status!.Value);
        if (error is not null)
            return Problem(detail: error, statusCode: StatusCodes.Status409Conflict);

        await db.SaveChangesAsync();
        return workOrder;
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var workOrder = await db.WorkOrders.FindAsync(id);
        if (workOrder is null)
            return NotFound();

        db.WorkOrders.Remove(workOrder);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
