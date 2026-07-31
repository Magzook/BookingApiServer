using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingApiServer.Controllers;

[ApiController]
[Authorize]
public class MiscController : ControllerBase
{
    [HttpGet]
    [Route("/user-info")]
    public IActionResult GetUserInfo()
    {
        var role = User.FindFirstValue(ClaimTypes.Role);
        var name = role switch
        {
            "admin" or "hostess" => User.FindFirstValue(ClaimTypes.Name),
            "guest" => User.FindFirstValue(ClaimTypes.Email),
            _ => null
        };
        if (role == null || name == null)
            return StatusCode(500);
        
        return Ok(new {role, name});
    }
}