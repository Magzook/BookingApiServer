using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookingApiServer.Data;
using BookingApiServer.DTOs;
using BookingApiServer.Models;

namespace BookingApiServer.Controllers;

[ApiController]
[Route("properties")]
public class PropertiesController(AppDbContext db) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Create([FromBody] PropertyRequest req)
    {
        if (!IsValidName(req.Name))
            return BadRequest(new ExceptionResponse(-1, "The property name is in an invalid format"));

        if (await db.Properties.AnyAsync(p => p.Name == req.Name))
            return Conflict(new ExceptionResponse(-2, "A property with the name already exists"));

        var property = new Property { Name = req.Name };
        db.Properties.Add(property);
        await db.SaveChangesAsync();

        return Ok(new { property.Id });
    }
    
    private static bool IsValidName(string name) =>
        !string.IsNullOrWhiteSpace(name);

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await db.Properties.Select(p => new { p.Id, p.Name }).ToListAsync());

    [HttpPatch("{id:int}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Update(int id, [FromBody] PropertyUpdateRequest req)
    {
        var property = await db.Properties.FindAsync(id);
        if (property is null)
            return NotFound();

        if (!IsValidName(req.NewName))
            return BadRequest(new { status = -1, msg = "The new property name is in an invalid format" });

        if (await db.Properties.AnyAsync(p => p.Name == req.NewName && p.Id != id))
            return Conflict(new { status = -2, msg = "A property with the name already exists" });

        property.Name = req.NewName;
        await db.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var property = await db.Properties.FindAsync(id);
        if (property is null)
            return NotFound();

        db.Properties.Remove(property);
        await db.SaveChangesAsync();
        return Ok();
    }
}