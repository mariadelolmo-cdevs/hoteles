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
    // tabla Reservas
    public DbSet<Reservation> Reservations => Set<Reservation>();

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

        // una reserva es historial: no se pierde al borrar la habitación, el hotel o el usuario
        modelBuilder.Entity<Reservation>()
            .HasOne(reservation => reservation.Room)
            .WithMany()
            .HasForeignKey(reservation => reservation.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Reservation>()
            .HasOne(reservation => reservation.User)
            .WithMany()
            .HasForeignKey(reservation => reservation.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}