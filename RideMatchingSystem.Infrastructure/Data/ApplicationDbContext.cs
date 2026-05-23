using Microsoft.EntityFrameworkCore;
using RideMatchingSystem.Core.Entities;

namespace RideMatchingSystem.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Driver> Drivers { get; set; }
        public DbSet<Rider> Riders { get; set; }
        public DbSet<Ride> Rides { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Driver configuration
            modelBuilder.Entity<Driver>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(100);
                entity.Property(e => e.PhoneNumber).IsRequired().HasMaxLength(20);
                entity.Property(e => e.VehicleNumber).IsRequired().HasMaxLength(20);
                entity.Property(e => e.VehicleModel).IsRequired().HasMaxLength(50);
                entity.HasIndex(e => e.Email).IsUnique();
                entity.HasIndex(e => e.IsOnline);
                entity.HasIndex(e => new { e.IsOnline, e.IsAvailable });
            });

            // Rider configuration
            modelBuilder.Entity<Rider>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(100);
                entity.Property(e => e.PhoneNumber).IsRequired().HasMaxLength(20);
                entity.HasIndex(e => e.Email).IsUnique();
            });

            // Ride configuration
            modelBuilder.Entity<Ride>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Status).HasConversion<string>();
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.RiderId);
                entity.HasIndex(e => e.DriverId);
                entity.HasOne(e => e.Rider)
                    .WithMany(r => r.Rides)
                    .HasForeignKey(e => e.RiderId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Driver)
                    .WithMany(d => d.Rides)
                    .HasForeignKey(e => e.DriverId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
