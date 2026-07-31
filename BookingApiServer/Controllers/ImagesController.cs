using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BookingApiServer.Services;

namespace BookingApiServer.Controllers;

[ApiController]
[Route("images")]
public class ImagesController(ImageStorageService storage) : ControllerBase
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    [HttpGet("{id}")]
    public IActionResult GetById(string id)
    {
        var fullPath = Path.Combine(storage.StoragePath, id);
        if (!System.IO.File.Exists(fullPath))
            return NotFound();

        var ext      = Path.GetExtension(id).ToLowerInvariant();
        var mimeType = ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png"            => "image/png",
            ".webp"           => "image/webp",
            _                 => "application/octet-stream"
        };
        
        return PhysicalFile(fullPath, mimeType);
    }

    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            return BadRequest(new { status = -1, msg = "The file is not a valid image" });

        var fileName = await storage.SaveAsync(file);
        return Ok(new { id = fileName });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "admin")]
    public IActionResult Delete(string id)
    {
        if (!storage.Exists(id))
            return NotFound();

        storage.Delete(id);
        return Ok();
    }
}