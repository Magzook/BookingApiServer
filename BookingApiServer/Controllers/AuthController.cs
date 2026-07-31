using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookingApiServer.Data;
using BookingApiServer.DTOs;
using BookingApiServer.Helpers;
using BookingApiServer.Models;
using BookingApiServer.Services;

namespace BookingApiServer.Controllers;

[ApiController]
public class AuthController(
    AppDbContext db,
    EmailConfirmationService confirmationService,
    EmailSenderService emailSender) : ControllerBase
{
    [HttpPost("sign-up")]
    public async Task<IActionResult> SignUp([FromBody] SignUpRequest req)
    {
        if (Helper.TryParseEmail(req.Email) is null)
            return BadRequest(new ExceptionResponse(-1, "The email is in an invalid format"));
        
        if (!Helper.PasswordRegex.IsMatch(req.Password))
            return BadRequest(new ExceptionResponse(-2, "The password is in an invalid format"));

        if (string.IsNullOrWhiteSpace(req.LastName)
            || string.IsNullOrWhiteSpace(req.FirstName)
            || req.BirthDate == default
            || string.IsNullOrWhiteSpace(req.DocumentNumber))
        {
            return BadRequest(new ExceptionResponse(
                -3,
                "Last name, first name, birthdate and document number cannot be empty"));
        }

        if (await db.GuestAuthInfos.AnyAsync(i => i.Email == req.Email))
            return Conflict(new ExceptionResponse(-4, "The email is already taken"));

        var passwordHash = Helper.HashPassword(req.Password);
        var (registrationId, code) = confirmationService.AddPending(
            req.Email,
            passwordHash,
            req.LastName,
            req.FirstName,
            req.MiddleName,
            req.BirthDate,
            req.DocumentNumber);

        await emailSender.SendRegistrationCodeAsync(req.Email, code);

        return Ok(new { registrationId });
    }

    [HttpPost("sign-up/confirmEmail")]
    public async Task<IActionResult> ConfirmSignUp(
        [FromQuery] string registrationId,
        [FromBody] ConfirmEmailRequest req)
    {
        var (pending, expired) = confirmationService.ConfirmPending(registrationId, req.ConfirmationCode);

        if (expired)
            return BadRequest(new ExceptionResponse(-1, "The registration id is expired"));

        if (pending is null)
            return BadRequest(new ExceptionResponse(-2, "The confirmation status is invalid"));

        var guest = new Guest
        {
            LastName       = pending.LastName,
            FirstName      = pending.FirstName,
            MiddleName     = pending.MiddleName,
            BirthDate      = pending.BirthDate,
            DocumentNumber = pending.DocumentNumber,
            IsRegistered = true
        };
        db.Guests.Add(guest);
        await db.SaveChangesAsync();
 
        db.GuestAuthInfos.Add(new GuestAuthInfo
        {
            GuestId      = guest.Id,
            Email        = pending.Email,
            PasswordHash = pending.PasswordHash,
        });
        await db.SaveChangesAsync();

        return await SignInAsGuestAndReturnOk(guest.Id.ToString(), pending.Email);
    }

    [HttpPost("sign-in")]
    public async Task<IActionResult> SignIn([FromBody] SignInRequest req)
    {
        var authInfo = db.GuestAuthInfos
            .FirstOrDefault(a => a.Email == req.Email);

        if (authInfo is not null && Helper.VerifyPassword(req.Password, authInfo.PasswordHash))
            return await SignInAsGuestAndReturnOk(authInfo.GuestId.ToString(), authInfo.Email);
        
        return BadRequest(new ExceptionResponse(-1, "Email or password is incorrect"));
    }

    [HttpPost("sign-in-as-staff")]
    public async Task<IActionResult> SignInAsStaff([FromBody] StaffSignInRequest req)
    {
        var adminAuthInfo = db.AdminAuthInfos
            .FirstOrDefault(a => a.Login == req.Login);

        if (adminAuthInfo is not null && Helper.VerifyPassword(req.Password, adminAuthInfo.PasswordHash))
            return await SignInAsStaffAndReturnOk(adminAuthInfo.Id.ToString(), adminAuthInfo.Login, "admin");
        
        var hostessAuthInfo = db.HostessAuthInfos
            .FirstOrDefault(a => a.Login == req.Login);
        
        if (hostessAuthInfo is not null && Helper.VerifyPassword(req.Password, hostessAuthInfo.PasswordHash))
            return await SignInAsStaffAndReturnOk(hostessAuthInfo.Id.ToString(), hostessAuthInfo.Login, "hostess");
        
        return BadRequest(new ExceptionResponse(-1, "Login or password is incorrect"));
    }
    
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok();
    }

    private async Task<IActionResult> SignInAsStaffAndReturnOk(string id, string login, string role)
    {
        await SignInWithClaims([
            new Claim(ClaimTypes.NameIdentifier, id),
            new Claim(ClaimTypes.Name, login),
            new Claim(ClaimTypes.Role, role)
        ]);
        return Ok();
    }
    
    private async Task<IActionResult> SignInAsGuestAndReturnOk(string id, string email)
    {
        await SignInWithClaims([
            new Claim(ClaimTypes.NameIdentifier, id),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, "guest")
        ]);
        return Ok();
    }
    
    private Task SignInWithClaims(List<Claim> claims)
    {
        var identity  = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
 
        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = true });
    }
}