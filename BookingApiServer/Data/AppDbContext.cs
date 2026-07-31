using Microsoft.EntityFrameworkCore;
using BookingApiServer.Models;

namespace BookingApiServer.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Guest> Guests => Set<Guest>();
    public DbSet<Resource> Resources => Set<Resource>();
    public DbSet<Image> Images => Set<Image>();
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<WorkingDay> WorkingDays => Set<WorkingDay>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<GuestAuthInfo> GuestAuthInfos => Set<GuestAuthInfo>();
    public DbSet<HostessAuthInfo> HostessAuthInfos => Set<HostessAuthInfo>();
    public DbSet<AdminAuthInfo> AdminAuthInfos => Set<AdminAuthInfo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Resource>()
            .HasMany(r => r.Properties)
            .WithMany(p => p.Resources)
            .UsingEntity(j =>
            {
                j.ToTable("properties_resources");
                j.Property("ResourcesId").HasColumnName("resource_id");
                j.Property("PropertiesId").HasColumnName("property_id");
            });
    }
}