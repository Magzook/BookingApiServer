using BookingApiServer.Data;
using BookingApiServer.DTOs;
using BookingApiServer.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BookingApiServer.Services;

public class BookingService(AppDbContext db)
{
    private static readonly int StepMinutes = 15;
    private static readonly TimeOnly OpeningTime = new TimeOnly(9, 00);
    private static readonly TimeOnly ClosingTime = new TimeOnly(22, 00);
    
    private static String TimeAsString(TimeOnly time) => $"{time.Hour}:{time.Minute}";
    private static BookingResult ConflictResponse =>
        new BookingResult.Conflict(
            new ExceptionResponse(-2, "The time and duration intersect with an existing booking"));

    public async Task<BookingResult> CreateBookingAsync(
        int resourceId, int guestId, CreateBookingRequest req)
    {
        var resource = await db.Resources.FindAsync(resourceId);
        if (resource is null)
            return new BookingResult.NotFound();

        var (isValid, result) = await ValidateAsync(req);
        if (!isValid)
            return result!;

        if (await IntersectsExistingBookingAsync(resourceId, req))
            return ConflictResponse;

        return await CreateAndInsertAsync(resource, guestId, req);
    }
    
    private async Task<(bool isValid, BookingResult? result)> ValidateAsync(
        CreateBookingRequest req)
    {
        if (!await db.WorkingDays.AnyAsync(w => w.Day == req.Day))
        {
            return (false, new BookingResult.BadRequest(
                new ExceptionResponse(
                    -1, 
                    "The day is not a working day")));
        }
        
        if (req.TimeFrom.Minute % StepMinutes != 0)
        {
            return (false, new BookingResult.BadRequest(
                new ExceptionResponse(
                    -3, 
                    $"The time must be a multiple of {StepMinutes} minutes")));
        }

        if (req.TimeFrom < OpeningTime || req.TimeFrom > ClosingTime)
        {
            return (false, new BookingResult.BadRequest(
                new ExceptionResponse(
                    -4, 
                    $"The time must be between" + 
                    $" {TimeAsString(OpeningTime)} and {TimeAsString(ClosingTime)}")));
        }

        if (req.DurationMinutes % StepMinutes != 0 || req.DurationMinutes <= 0)
        {
            return (false, new BookingResult.BadRequest(
                new ExceptionResponse(
                    -5, 
                    $"The duration must be positive " +
                    $"and a multiple of {StepMinutes} minutes")));
        }

        if (req.TimeFrom.AddMinutes(req.DurationMinutes) > ClosingTime)
        {
            return (false, new BookingResult.BadRequest(
                new ExceptionResponse(
                    -6, 
                    $"The booking must end by {TimeAsString(ClosingTime)}")));
        }
        
        return (true, null);
    }

    private async Task<bool> IntersectsExistingBookingAsync
        (int resourceId, CreateBookingRequest req)
    {
        return await db.Bookings
            .Where(b => b.ResourceId == resourceId && b.Day == req.Day)
            .AnyAsync(b => 
                b.TimeFrom < req.TimeFrom.AddMinutes(req.DurationMinutes)
                && req.TimeFrom < b.TimeFrom.AddMinutes(req.DurationMinutes));
    }

    private async Task<BookingResult> CreateAndInsertAsync(
        Resource resource, int guestId, CreateBookingRequest req)
    {
        var booking = new Booking
        {
            ResourceId      = resource.Id,
            GuestId         = guestId,
            Day             = req.Day,
            TimeFrom        = req.TimeFrom,
            DurationMinutes = req.DurationMinutes,
            Price           = resource.PricePerHour * (decimal)req.DurationMinutes / 60,
        };
        
        db.Bookings.Add(booking);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) 
            when (ex.InnerException is PostgresException { ConstraintName: "chk_no_overlap" })
        {
            return ConflictResponse;
        }
        return new BookingResult.Success(booking);
    }

    public abstract record BookingResult
    {
        public record Success(Booking Booking) : BookingResult;
        public record NotFound() : BookingResult;
        public record BadRequest(ExceptionResponse Error) : BookingResult;
        public record Conflict(ExceptionResponse Error) : BookingResult;
    }
}