namespace BookingApiServer.Helpers;

public class Helper
{
    public static readonly System.Text.RegularExpressions.Regex PasswordRegex =
        new(@"^.{8,}$", System.Text.RegularExpressions.RegexOptions.Compiled);
    
    public static string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }
    
    public static System.Net.Mail.MailAddress? TryParseEmail(string email)
    {
        try { return new System.Net.Mail.MailAddress(email); }
        catch { return null; }
    }

    public static bool VerifyPassword(string text, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(text, hash);
    }
}