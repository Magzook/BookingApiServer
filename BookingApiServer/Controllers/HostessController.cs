using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookingApiServer.Data;
using BookingApiServer.DTOs;
using BookingApiServer.Models;
using Npgsql;

namespace BookingApiServer.Controllers;

[ApiController]
[Route("hostess")]
[Authorize(Roles = "hostess")]
public class HostessController(AppDbContext db) : ControllerBase
{
    [HttpGet("bookings/byDay/{date}")]
    public async Task<IActionResult> GetByDay(DateOnly date)
    {
        if (!await db.WorkingDays.AnyAsync(w => w.Day == date))
            return NotFound();

        return Ok(await db.Bookings
            .Where(b => b.Day == date)
            .Select(b => new
            {
                b.Id,
                Resource = new
                {
                    b.Resource.Id,
                    b.Resource.Name,
                },
                Guest = new
                {
                    b.Guest.Id,
                    b.Guest.LastName,
                    b.Guest.FirstName,
                    b.Guest.MiddleName,
                    b.Guest.BirthDate,
                    b.Guest.DocumentNumber,
                    b.Guest.IsRegistered
                },
                b.TimeFrom,
                b.DurationMinutes,
                b.Price,
            })
            .ToListAsync());
    }

    [HttpPost("bookings")]
    public async Task<IActionResult> CreateBookingForGuest(
        [FromQuery] int resourceId, CreateBookingForGuestRequest req)
    {
        var resource = await db.Resources.FindAsync(resourceId);
        if (resource is null)
            return NotFound();

        if (!await db.WorkingDays.AnyAsync(w => w.Day == req.Day))
            return BadRequest(new { status = -1, msg = "The day is not a working day" });
        
        var guest = new Guest
        {
            LastName       = req.LastName,
            FirstName      = req.FirstName,
            MiddleName     = req.MiddleName,
            BirthDate      = req.BirthDate,
            DocumentNumber = req.DocumentNumber,
            IsRegistered = false
        };
 
        db.Guests.Add(guest);
        await db.SaveChangesAsync(); // guest.Id заполнится после сохранения
        
        var price   = resource.PricePerHour * (decimal)req.DurationMinutes / 60;
        var booking = new Booking
        {
            ResourceId       = resourceId,
            GuestId          = guest.Id,
            Day              = req.Day,
            TimeFrom         = req.TimeFrom,
            DurationMinutes  = req.DurationMinutes,
            Price            = price,
        };

        db.Bookings.Add(booking);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg)
        {
            return pg.ConstraintName switch
            {
                "chk_no_overlap"       => Conflict(new  { status = -2, msg = "The time and duration intersect with an existing booking" }),
                "chk_time_from_step"   => BadRequest(new { status = -3, msg = "The time must be a multiple of 15 minutes" }),
                "chk_time_from_range"  => BadRequest(new { status = -4, msg = "The time must be between 09:00 and 21:45" }),
                "chk_duration_step"    => BadRequest(new { status = -5, msg = "The duration must be a multiple of 15 minutes" }),
                "chk_duration_range"   => BadRequest(new { status = -6, msg = "The booking must end by 22:00" }),
                _                      => StatusCode(500, new { status = -7, msg = pg.MessageText })
            };
        }

        return Ok(new { booking.Id });
    }

    [HttpDelete("bookings/{id:int}")]
    public async Task<IActionResult> CancelBookingForGuest(int id)
    {
        var booking = await db.Bookings
            .Include(b => b.Guest)
            .FirstOrDefaultAsync(b => b.Id == id);
        if (booking is null)
            return NotFound();

        if (booking.Guest.IsRegistered)
            return StatusCode(400, new { status = -1, msg = "The booking was created by a registered guest" });

        db.Bookings.Remove(booking);
        await db.SaveChangesAsync();
        return Ok();
    }
}