using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookingApiServer.Data;
using BookingApiServer.DTOs;
using BookingApiServer.Models;

namespace BookingApiServer.Controllers;

[ApiController]
[Route("working_days")]
public class WorkingDaysController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await db.WorkingDays.Select(w => w.Day).ToListAsync());

    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Create([FromBody] WorkingDayRequest req)
    {
        if (await db.WorkingDays.AnyAsync(w => w.Day == req.Day))
            return Conflict();

        db.WorkingDays.Add(new WorkingDay { Day = req.Day });
        await db.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("{date}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(DateOnly date)
    {
        var workingDay = await db.WorkingDays.FindAsync(date);
        if (workingDay is null)
            return NotFound();

        if (await db.Bookings.AnyAsync(b => b.Day == date))
            return BadRequest(new { status = -1, msg = "There are bookings associated with the date" });

        db.WorkingDays.Remove(workingDay);
        await db.SaveChangesAsync();
        return Ok();
    }
}