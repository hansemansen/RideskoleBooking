using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HorseBooking.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
    {
        public DbSet<Horse> Horses => Set<Horse>();
        public DbSet<Rider> Riders => Set<Rider>();
        public DbSet<FixedBooking> FixedBookings => Set<FixedBooking>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Horse>(entity =>
            {
                entity.HasIndex(horse => horse.Name).IsUnique();
                entity.Property(horse => horse.Name).IsRequired().HasMaxLength(80);
            });

            builder.Entity<Rider>(entity =>
            {
                entity.Property(rider => rider.Name).IsRequired().HasMaxLength(100);
                entity.Property(rider => rider.PhoneNumber).IsRequired().HasMaxLength(64);
            });

            builder.Entity<FixedBooking>(entity =>
            {
                entity.HasOne(booking => booking.Horse)
                    .WithMany(horse => horse.FixedBookings)
                    .HasForeignKey(booking => booking.HorseId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(booking => booking.Rider)
                    .WithMany(rider => rider.FixedBookings)
                    .HasForeignKey(booking => booking.RiderId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(booking => new { booking.DayOfWeek, booking.StartHour, booking.HorseId });
                entity.HasIndex(booking => new { booking.DayOfWeek, booking.StartHour, booking.RiderId });
                entity.ToTable(table =>
                {
                    table.HasCheckConstraint("CK_FixedBookings_DayOfWeek", "DayOfWeek BETWEEN 0 AND 6");
                    table.HasCheckConstraint("CK_FixedBookings_StartHour", "StartHour BETWEEN 15 AND 19");
                    table.HasCheckConstraint("CK_FixedBookings_DateRange", "EndDate IS NULL OR EndDate > StartDate");
                });
            });
        }
    }
}
