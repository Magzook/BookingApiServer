using System.ComponentModel.DataAnnotations;

namespace BookingApiServer.DTOs;

public record ExceptionResponse(int Status, string Msg);

public record SignUpRequest(
    string   Email,
    string   Password,
    string   LastName,
    string   FirstName,
    string   MiddleName,
    DateOnly BirthDate,
    string   DocumentNumber);

public record ConfirmEmailRequest(string ConfirmationCode);

public record SignInRequest(string Email, string Password);
 
public record StaffSignInRequest(string Login, string Password);

public record ProfileResponse(
    string   Email,
    string   LastName,
    string   FirstName,
    string   MiddleName,
    DateOnly BirthDate,
    string   DocumentNumber);

public record UpdatePersonalRequest(
    string?   NewLastName,
    string?   NewFirstName,
    string?   NewMiddleName,
    DateOnly? NewBirthDate,
    string?   NewDocumentNumber);

public record UpdatePasswordRequest(string OldPassword, string NewPassword);

public record UpdateEmailRequest(string NewEmail);

public record ConfirmEmailChangeRequest(string ConfirmationCode);

public record WorkingDayRequest(DateOnly Day);

public record PropertyRequest(string Name);

public record PropertyUpdateRequest(string NewName);

public record CreateResourceRequest(
    string Name,
    string? ShortDescription,
    string? FullDescription,
    int PricePerHour,
    List<string> ImagesIds,
    List<int> PropertiesIds
);

public record UpdateResourceRequest(
    string? NewName,
    string? ShortDescription,
    string? FullDescription,
    int? PricePerHour,
    List<string>? ImagesIds,
    List<int>? PropertiesIds
);

public record CreateBookingRequest(
    DateOnly Day,
    TimeOnly TimeFrom,
    int DurationMinutes);

public record CreateBookingForGuestRequest(
    string LastName,
    string FirstName,
    string MiddleName,
    DateOnly BirthDate,
    string DocumentNumber,
    DateOnly Day,
    TimeOnly TimeFrom,
    int DurationMinutes
);