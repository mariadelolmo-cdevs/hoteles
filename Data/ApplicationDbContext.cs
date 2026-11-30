using hoteles.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace hoteles.Data;

// IdentityDbContext añade las tablas de usuarios y roles
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // tabla Hoteles
    public DbSet<Hotel> Hotels => Set<Hotel>();
    // tabla Habitaciones
    public DbSet<Room> Rooms => Set<Room>();
    // tabla Reseñas
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // configuración de las tablas de Identity

        modelBuilder.Entity<ApplicationUser>()
            .Property(user => user.DisplayName)
            .HasMaxLength(100);

        // al borrar un hotel se borran sus reseñas
        modelBuilder.Entity<Review>()
            .HasOne(review => review.Hotel)
            .WithMany(hotel => hotel.Reviews)
            .HasForeignKey(review => review.HotelId)
            .OnDelete(DeleteBehavior.Cascade);

        // un usuario con reseñas no se puede borrar: se desactiva
        modelBuilder.Entity<Review>()
            .HasOne(review => review.User)
            .WithMany()
            .HasForeignKey(review => review.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}