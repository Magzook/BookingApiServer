using BookingApiServer.Data;
using BookingApiServer.Helpers;
using BookingApiServer.Models;

namespace BookingApiServer.Services;

public class SeederService(AppDbContext db)
{
    public async Task SeedAsync()
    {
        await SeedAdminAsync();
        await SeedHostessAsync();
    }
 
    private async Task SeedAdminAsync()
    {
        if (db.AdminAuthInfos.Any())
            return;
 
        db.AdminAuthInfos.Add(new AdminAuthInfo
        {
            Login        = "admin",
            PasswordHash = Helper.HashPassword("1111"),
        });
 
        await db.SaveChangesAsync();
    }
 
    private async Task SeedHostessAsync()
    {
        if (db.HostessAuthInfos.Any())
            return;
 
        db.HostessAuthInfos.Add(new HostessAuthInfo
        {
            Login        = "hostess",
            PasswordHash = Helper.HashPassword("1111"),
        });
 
        await db.SaveChangesAsync();
    }
}