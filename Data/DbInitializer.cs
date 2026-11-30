using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using hoteles.Models;

namespace hoteles.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();

        // aplica  migraciones pendientes al arrancar la app
        context.Database.Migrate();

        // crear roles
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        await EnsureRoleAsync(roleManager, RoleNames.Admin);
        await EnsureRoleAsync(roleManager, RoleNames.User);

        // crear usuarios demo
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        await EnsureUserAsync(userManager, "admin", "admin@hoteles.local", "Administrador", "Admin123!", RoleNames.Admin);
        await EnsureUserAsync(userManager, "user", "user@hoteles.local", "Usuario de demo", "User123!", RoleNames.User);

        // crear hoteles demo
        if (!context.Hotels.Any()) // se ejecuta si la tabla Hotels está vacío
        {
            context.Hotels.AddRange(
                new Hotel { Name = "Hotel Lavandera Blanca", City = "Argentona", Stars = 4, AveragePrice = 95, Active = true, OpeningDate = new DateOnly(2010, 5, 20), HotelType = HotelType.Beach },
                new Hotel { Name = "Carbonero Común Palace", City = "Madrid", Stars = 5, AveragePrice = 180, Active = true, OpeningDate = new DateOnly(2001, 9, 14), HotelType = HotelType.City },
                new Hotel { Name = "Refugio de la Grajilla", City = "Jaca", Stars = 3, AveragePrice = 70, Active = true, OpeningDate = new DateOnly(1980, 2, 1), HotelType = HotelType.Mountain },
                new Hotel { Name = "Casa Rural La Oropéndola", City = "Jaén", Stars = 2, AveragePrice = 55, Active = false, OpeningDate = new DateOnly(1998, 7, 23), HotelType = HotelType.Rural }
            );
            context.SaveChanges();
        }

        // crear habitaciones demo
        if (!context.Rooms.Any())
        {
            var lavandera = context.Hotels.FirstOrDefault(h => h.Name == "Hotel Lavandera Blanca");
            var carbonero = context.Hotels.FirstOrDefault(h => h.Name == "Carbonero Común Palace");
            var refugio = context.Hotels.FirstOrDefault(h => h.Name == "Refugio de la Grajilla");

            context.Rooms.AddRange(
                new Room { Number = "101", Capacity = 2, Price = 85, Available = true, Hotel = lavandera },
                new Room { Number = "102", Capacity = 2, Price = 85, Available = false, Hotel = lavandera },
                new Room { Number = "201", Capacity = 4, Price = 140, Available = true, Hotel = lavandera },
                new Room { Number = "301", Capacity = 1, Price = 120, Available = true, Hotel = carbonero },
                new Room { Number = "302", Capacity = 2, Price = 195, Available = true, Hotel = carbonero },
                new Room { Number = "1", Capacity = 2, Price = 60, Available = true, Hotel = refugio },
                new Room { Number = "2", Capacity = 3, Price = 80, Available = false, Hotel = refugio }
            );
            context.SaveChanges();
        }

        Console.WriteLine($"Hoteles en la base de datos: {context.Hotels.Count()}");
        Console.WriteLine($"Habitaciones en la base de datos: {context.Rooms.Count()}");
    }

    private static async Task EnsureRoleAsync(RoleManager<IdentityRole> roleManager, string roleName)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"No se pudo crear el rol {roleName}.");
            }
        }
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string username,
        string email,
        string displayName,
        string password,
        string role)
    {
        var user = await userManager.FindByNameAsync(username);
        if (user == null)
        {
            user = new ApplicationUser { UserName = username, Email = email, DisplayName = displayName };
            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException($"No se pudo crear el usuario demo {username}.");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException($"No se pudo asignar el rol {role} a {username}.");
            }
        }
    }
}