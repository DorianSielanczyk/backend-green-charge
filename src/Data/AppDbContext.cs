using GreenCharge.API.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GreenCharge.API.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Charger> Chargers => Set<Charger>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Charger>(charger =>
        {
            charger.Property(c => c.Name).HasMaxLength(100);
            charger.Property(c => c.Location).HasMaxLength(200);

            charger.HasData(
                new Charger { Id = 1, Name = "GC-001", Location = "London, Camden High Street" },
                new Charger { Id = 2, Name = "GC-002", Location = "London, Canary Wharf, Bank Street" },
                new Charger { Id = 3, Name = "GC-003", Location = "London, Stratford, Westfield Avenue" },
                new Charger { Id = 4, Name = "GC-004", Location = "London, Shoreditch, Old Street" });
        });

        modelBuilder.Entity<Reservation>(reservation =>
        {
            reservation.Property(r => r.UserId).HasMaxLength(64);

            reservation
                .HasOne(r => r.Charger)
                .WithMany(c => c.Reservations)
                .HasForeignKey(r => r.ChargerId)
                .OnDelete(DeleteBehavior.Cascade);

            reservation.HasIndex(r => new { r.ChargerId, r.StartsAt });
            reservation.HasIndex(r => r.UserId);
        });
    }
}
