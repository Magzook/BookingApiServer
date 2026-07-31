using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookingApiServer.Data;
using BookingApiServer.DTOs;
using BookingApiServer.Models;
using BookingApiServer.Services;

namespace BookingApiServer.Controllers;

[ApiController]
[Route("resources")]
public class ResourcesController(AppDbContext db, ImageStorageService storage) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await db.Resources
            .Select(r => new
            {
                r.Id,
                r.Name,
                r.ShortDescription,
                r.PricePerHour,
                FirstImageId = r.Images
                    .OrderBy(i => i.Order)
                    .Select(i => (string?)i.IdInStorage)
                    .FirstOrDefault(),
                PropertiesIds = r.Properties.Select(p => p.Id).ToList()
            })
            .ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var resource = await db.Resources
            .Where(r => r.Id == id)
            .Select(r => new
            {
                r.Name,
                r.ShortDescription,
                r.FullDescription,
                r.PricePerHour,
                ImagesIds     = r.Images
                    .OrderBy(i => i.Order)
                    .Select(i => i.IdInStorage)
                    .ToList(),
                PropertiesIds = r.Properties.Select(p => p.Id).ToList(),
                AllBookings   = r.Bookings
                    .GroupBy(b => b.Day)
                    .Select(g => new
                    {
                        Day      = g.Key,
                        Bookings = g.Select(b => new
                        {
                            b.TimeFrom,
                            b.DurationMinutes,
                        }).ToList()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (resource is null)
            return NotFound();

        return Ok(resource);
    }

    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Create([FromBody] CreateResourceRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { status = -1, msg = "The name is in an invalid format" });

        if (req.ShortDescription is not null && string.IsNullOrWhiteSpace(req.ShortDescription))
            return BadRequest(new { status = -2, msg = "The short description is in an invalid format" });

        if (req.FullDescription is not null && string.IsNullOrWhiteSpace(req.FullDescription))
            return BadRequest(new { status = -3, msg = "The full description is in an invalid format" });

        if (req.PricePerHour < 0)
            return BadRequest(new { status = -4, msg = "The price per hour is in an invalid format" });

        var missingImage = req.ImagesIds.Distinct().FirstOrDefault(id => !storage.Exists(id));
        if (missingImage is not null)
            return NotFound(new { status = -5, msg = $"The image with id {missingImage} not found" });

        var foundPropertyIds = await db.Properties
            .Where(p => req.PropertiesIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync();
        var missingProperty = req.PropertiesIds.Distinct().FirstOrDefault(id => !foundPropertyIds.Contains(id));
        if (missingProperty != default)
            return NotFound(new { status = -6, msg = $"The property with id {missingProperty} not found" });

        if (await db.Resources.AnyAsync(r => r.Name == req.Name))
            return Conflict(new { status = -7, msg = "There is a resource with the same name" });

        var properties = await db.Properties.Where(p => req.PropertiesIds.Contains(p.Id)).ToListAsync();
        var resource = new Resource
        {
            Name             = req.Name,
            ShortDescription = req.ShortDescription,
            FullDescription  = req.FullDescription,
            PricePerHour     = req.PricePerHour,
            Properties       = properties,
            Images           = req.ImagesIds
                .Distinct()
                .Select((id, index) => new Image { IdInStorage = id, Order = index })
                .ToList(),
        };

        db.Resources.Add(resource);
        await db.SaveChangesAsync();

        return Ok(new { resource.Id });
    }

    [HttpPatch("{id:int}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateResourceRequest req)
    {
        var resource = await db.Resources
            .Include(r => r.Images)
            .Include(r => r.Properties)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (resource is null)
            return NotFound();

        if (req.NewName is not null && string.IsNullOrWhiteSpace(req.NewName))
            return BadRequest(new { status = -1, msg = "The new name is in an invalid format" });

        if (req.ShortDescription is not null && string.IsNullOrWhiteSpace(req.ShortDescription))
            return BadRequest(new { status = -2, msg = "The new short description is in an invalid format" });

        if (req.FullDescription is not null && string.IsNullOrWhiteSpace(req.FullDescription))
            return BadRequest(new { status = -3, msg = "The new full description is in an invalid format" });

        if (req.PricePerHour is not null && req.PricePerHour < 0)
            return BadRequest(new { status = -4, msg = "The new price per hour is in an invalid format" });

        if (req.ImagesIds is not null)
        {
            var missingImage = req.ImagesIds.Distinct().FirstOrDefault(fileId => !storage.Exists(fileId));
            if (missingImage is not null)
                return NotFound(new { status = -5, msg = $"The image with id {missingImage} not found" });
        }

        if (req.PropertiesIds is not null)
        {
            var foundPropertyIds = await db.Properties
                .Where(p => req.PropertiesIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToListAsync();
            var missingProperty = req.PropertiesIds.Distinct().FirstOrDefault(pid => !foundPropertyIds.Contains(pid));
            if (missingProperty != default)
                return NotFound(new { status = -6, msg = $"The property with id {missingProperty} not found" });
        }

        if (req.NewName is not null && await db.Resources.AnyAsync(r => r.Name == req.NewName && r.Id != id))
            return Conflict(new { status = -7, msg = "There is a resource with the same new name" });

        if (req.NewName          is not null) resource.Name             = req.NewName;
        if (req.ShortDescription is not null) resource.ShortDescription = req.ShortDescription;
        if (req.FullDescription  is not null) resource.FullDescription  = req.FullDescription;
        if (req.PricePerHour     is not null) resource.PricePerHour     = req.PricePerHour.Value;

        if (req.ImagesIds is not null)
        {
            db.Images.RemoveRange(resource.Images);
            resource.Images = req.ImagesIds
                .Distinct()
                .Select((fileId, index) => new Image { IdInStorage = fileId, Order = index })
                .ToList();
        }

        if (req.PropertiesIds is not null)
            resource.Properties = await db.Properties.Where(p => req.PropertiesIds.Contains(p.Id)).ToListAsync();

        await db.SaveChangesAsync();
        return Ok(new { resource.Id });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var resource = await db.Resources.FindAsync(id);
        if (resource is null)
            return NotFound();

        if (await db.Bookings.AnyAsync(b => b.ResourceId == id))
            return BadRequest(new { status = -1, msg = "There are bookings associated with the resource" });

        db.Resources.Remove(resource);
        await db.SaveChangesAsync();
        return Ok();
    }
}