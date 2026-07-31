using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookingApiServer.Data;
using BookingApiServer.DTOs;
using BookingApiServer.Services;
using BookingApiServer.Helpers;

namespace BookingApiServer.Controllers;

[ApiController]
[Route("profile")]
[Authorize(Roles = "guest")]
public class GuestProfileController(
    AppDbContext db,
    EmailConfirmationService confirmationService,
    EmailSenderService emailSender) : ControllerBase
{
    [HttpGet]
    public IActionResult GetProfile()
    {
        var guestId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
 
        var profile = db.GuestAuthInfos
            .Where(a => a.GuestId == guestId)
            .Select(a => new ProfileResponse(
                a.Email,
                a.Guest.LastName,
                a.Guest.FirstName,
                a.Guest.MiddleName,
                a.Guest.BirthDate,
                a.Guest.DocumentNumber))
            .FirstOrDefault();
 
        if (profile is null)
            return NotFound();
 
        return Ok(profile);
    }

    [HttpPatch("email")]
    public async Task<IActionResult> UpdateEmail([FromBody] UpdateEmailRequest req)
    {
        var guestId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        if (Helper.TryParseEmail(req.NewEmail) is null)
            return BadRequest(new { status = -1, msg = "The email is in an invalid format" });

        if (await db.GuestAuthInfos.AnyAsync(i => i.Email == req.NewEmail && i.GuestId != guestId))
            return Conflict(new { status = -2, msg = "The new email is already taken" });

        var code = confirmationService.AddEmailChange(guestId, req.NewEmail);
        await emailSender.SendEmailChangeCodeAsync(req.NewEmail, code);
        return Ok(new { status = 0, msg = "Confirmation code sent. Valid for 2 minutes." });
    }

    [HttpPatch("email/confirm")]
    public async Task<IActionResult> ConfirmEmailChange([FromBody] ConfirmEmailChangeRequest req)
    {
        var guestId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var (change, expired) = confirmationService.ConfirmEmailChange(guestId, req.ConfirmationCode);

        if (expired)
            return BadRequest(new { status = -1, msg = "There isn't a pending email change request" });

        if (change is null)
            return BadRequest(new { status = -2, msg = "The confirmation status is invalid" });

        if (await db.GuestAuthInfos.AnyAsync(i => i.Email == change.NewEmail && i.GuestId != guestId))
            return Conflict(new { status = -3, msg = "The new email is already taken" });

        var info = await db.GuestAuthInfos.FirstAsync(i => i.GuestId == guestId);
        info.Email = change.NewEmail;
        await db.SaveChangesAsync();
        return Ok();
    }
    
    [HttpPatch("password")]
    public async Task<IActionResult> UpdatePassword([FromBody] UpdatePasswordRequest req)
    {
        var guestId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var guestAuthInfo   = await db.GuestAuthInfos.FirstAsync(u => u.GuestId == guestId);

        if (!Helper.VerifyPassword(req.OldPassword, guestAuthInfo.PasswordHash))
            return BadRequest(new { status = -1, msg = "The old password is incorrect" });

        if (!Helper.PasswordRegex.IsMatch(req.NewPassword))
            return BadRequest(new { status = -2, msg = "The new password is in an invalid format" });

        guestAuthInfo.PasswordHash = Helper.HashPassword(req.NewPassword);
        await db.SaveChangesAsync();
        return Ok();
    }
    
    [HttpPatch("personal")]
    public async Task<IActionResult> UpdatePersonal([FromBody] UpdatePersonalRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.NewLastName) && req.NewLastName is not null
            || string.IsNullOrWhiteSpace(req.NewFirstName) && req.NewFirstName is not null
            || req.NewBirthDate == default && req.NewBirthDate is not null
            || string.IsNullOrWhiteSpace(req.NewDocumentNumber) && req.NewDocumentNumber is not null)
        {
            return BadRequest(new
            {
                status = -1,
                msg = "Last name, first name, birthdate and document number cannot be empty"
            });
        }
 
        var guestId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
 
        var guest = await db.Guests.FindAsync(guestId);
        if (guest is null)
            return NotFound();
 
        if (req.NewLastName is not null)       guest.LastName       = req.NewLastName;
        if (req.NewFirstName is not null)      guest.FirstName      = req.NewFirstName;
        if (req.NewMiddleName is not null)     guest.MiddleName     = req.NewMiddleName;
        if (req.NewBirthDate is not null)      guest.BirthDate      = req.NewBirthDate.Value;
        if (req.NewDocumentNumber is not null) guest.DocumentNumber = req.NewDocumentNumber;
 
        await db.SaveChangesAsync();
        return Ok();
    }
}