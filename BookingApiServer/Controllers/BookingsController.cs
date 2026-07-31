using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookingApiServer.Data;
using BookingApiServer.DTOs;
using BookingApiServer.Services;

namespace BookingApiServer.Controllers;

[ApiController]
[Route("bookings")]
[Authorize(Roles = "guest")]
public class BookingsController(AppDbContext db, BookingService bookingService)
    : ControllerBase
{
    private int GuestId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var bookings = await db.Bookings
            .Where(b => b.GuestId == GuestId)
            .Select(b => new
            {
                b.Id,
                Resource = new
                {
                    b.Resource.Id,
                    b.Resource.Name,
                    FirstImageId = b.Resource.Images
                        .OrderBy(i => i.Order)
                        .Select(i => (string?)i.IdInStorage)
                        .FirstOrDefault(),
                },
                b.Day,
                b.TimeFrom,
                b.DurationMinutes,
                b.Price,
            })
            .ToListAsync();
        return Ok(bookings);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromQuery] int resourceId, [FromBody] CreateBookingRequest req)
    {
        var result = await bookingService.CreateBookingAsync(resourceId, GuestId, req);

        return result switch
        {
            BookingService.BookingResult.Success s      => Ok(new { s.Booking.Id }),
            BookingService.BookingResult.NotFound       => NotFound(),
            BookingService.BookingResult.BadRequest r   => BadRequest(r.Error),
            BookingService.BookingResult.Conflict r     => Conflict(r.Error),
            _ => StatusCode(500)
        };
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id)
    {
        var booking = await db.Bookings.FindAsync(id);
        if (booking is null)
            return NotFound();

        if (booking.GuestId != GuestId)
            return StatusCode(403, new { status = -1, msg = "The booking does not belong to you" });

        db.Bookings.Remove(booking);
        await db.SaveChangesAsync();
        return Ok();
    }
}