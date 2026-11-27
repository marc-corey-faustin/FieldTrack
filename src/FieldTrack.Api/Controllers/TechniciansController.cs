using FieldTrack.Api.Contracts;
using FieldTrack.Api.Data;
using FieldTrack.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FieldTrack.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/technicians")]
public class TechniciansController(FieldTrackDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<List<Technician>> GetAll() =>
        db.Technicians.AsNoTracking().OrderBy(t => t.Id).ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Technician>> GetById(int id)
    {
        var technician = await db.Technicians.FindAsync(id);
        return technician is null ? NotFound() : technician;
    }

    [HttpPost]
    public async Task<ActionResult<Technician>> Create(CreateTechnicianRequest request)
    {
        var technician = new Technician
        {
            Name = request.Name.Trim(),
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim()
        };

        db.Technicians.Add(technician);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = technician.Id }, technician);
    }

    // GET api/technicians/2/work-orders?status=Open
    [HttpGet("{id:int}/work-orders")]
    public async Task<ActionResult<List<WorkOrder>>> GetWorkOrders(int id, [FromQuery] WorkOrderStatus? status)
    {
        if (!await db.Technicians.AnyAsync(t => t.Id == id))
            return NotFound();

        var query = db.WorkOrders.Include(w => w.Technician).AsNoTracking().Where(w => w.TechnicianId == id);
        if (status is not null)
            query = query.Where(w => w.Status == status);

        return await query.OrderBy(w => w.Id).ToListAsync();
    }
}
