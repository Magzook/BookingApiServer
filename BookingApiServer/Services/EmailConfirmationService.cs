using System.Collections.Concurrent;

namespace BookingApiServer.Services;

public class EmailConfirmationService
{
    public record PendingRegistration(
        string Email,
        string PasswordHash,
        string LastName,
        string FirstName,
        string MiddleName,
        DateOnly BirthDate,
        string DocumentNumber,
        string ConfirmationCode,
        DateTime ExpiresAt
    );

    private readonly ConcurrentDictionary<string, PendingRegistration> _pending = new();
    
    public (string RegistrationId, string Code) AddPending(
        string email,
        string passwordHash,
        string lastName,
        string firstName,
        string middleName,
        DateOnly birthDate,
        string documentNumber)
    {
        PurgeExpired(_pending);

        var old = _pending
            .Where(kv => kv.Value.Email == email)
            .Select(kv => kv.Key).ToList();
        foreach (var key in old) _pending.TryRemove(key, out _);

        var registrationId = Guid.NewGuid().ToString("N");
        var confirmationCode           = GenerateCode();
        _pending[registrationId] = new PendingRegistration(
            email,
            passwordHash,
            lastName,
            firstName,
            middleName,
            birthDate,
            documentNumber,
            confirmationCode,
            Expiry());
        return (registrationId, confirmationCode);
    }
    
    public (PendingRegistration? Data, bool Expired) ConfirmPending(
        string registrationId, string confirmationCode)
    {
        PurgeExpired(_pending);

        if (!_pending.TryGetValue(registrationId, out var entry))
            return (null, Expired: true);

        if (entry.ConfirmationCode != confirmationCode)
            return (null, Expired: false);

        _pending.TryRemove(registrationId, out _);
        return (entry, Expired: false);
    }

    public bool IsPending(string email)
    {
        PurgeExpired(_pending);
        return _pending.Values.Any(e => e.Email == email);
    }

    public record PendingEmailChange(
        int UserId,
        string NewEmail,
        string Code,
        DateTime ExpiresAt
    );

    private readonly ConcurrentDictionary<int, PendingEmailChange> _emailChanges = new();

    public string AddEmailChange(int userId, string newEmail)
    {
        var code = GenerateCode();
        _emailChanges[userId] = new PendingEmailChange(userId, newEmail, code, Expiry());
        return code;
    }
    
    public (PendingEmailChange? Data, bool Expired) ConfirmEmailChange(int userId, string code)
    {
        if (!_emailChanges.TryGetValue(userId, out var entry))
            return (null, Expired: true);

        if (entry.ExpiresAt < DateTime.UtcNow)
        {
            _emailChanges.TryRemove(userId, out _);
            return (null, Expired: true);
        }

        if (entry.Code != code)
            return (null, Expired: false);

        _emailChanges.TryRemove(userId, out _);
        return (entry, Expired: false);
    }
    
    private static string GenerateCode() =>
        Random.Shared.Next(0, 1_000_000).ToString("D6");

    private static DateTime Expiry() => DateTime.UtcNow.AddMinutes(2);

    private static void PurgeExpired<T>(ConcurrentDictionary<string, T> dict) where T : class
    {
        var now = DateTime.UtcNow;
        foreach (var kv in dict)
        {
            var expired = kv.Value switch
            {
                PendingRegistration r => r.ExpiresAt < now,
                _ => false
            };
            if (expired) dict.TryRemove(kv.Key, out _);
        }
    }
}