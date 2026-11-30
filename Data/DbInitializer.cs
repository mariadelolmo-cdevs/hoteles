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

        // crear usuarios demo, solo si todavía no hay ningún usuario:
        // así no se recrean cuentas borradas ni se cambian los roles que haya puesto un administrador
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        if (!userManager.Users.Any())
        {
            await CreateDemoUserAsync(userManager, "admin", "admin@hoteles.local", "Administrador", "Admin123!", RoleNames.Admin);
            await CreateDemoUserAsync(userManager, "user", "user@hoteles.local", "Usuario de demo", "User123!", RoleNames.User);
            await CreateDemoUserAsync(userManager, "abubilla", "abubilla@hoteles.local", "Ana Abubilla", "User123!", RoleNames.User);
            await CreateDemoUserAsync(userManager, "jilguero", "jilguero@hoteles.local", "Javier Jilguero", "User123!", RoleNames.User);
            // una cuenta desactivada, que no puede iniciar sesión
            await CreateDemoUserAsync(userManager, "vencejo", "vencejo@hoteles.local", "Vera Vencejo", "User123!", RoleNames.User, isActive: false);
        }

        // crear hoteles demo con sus habitaciones
        if (!context.Hotels.Any()) // se ejecuta si la tabla Hotels está vacío
        {
            // los primeros hoteles tienen más habitaciones y los últimos menos
            context.Hotels.AddRange(
                DemoHotel("Hotel Lavandera Blanca", "Argentona", 4, HotelType.Beach, new DateOnly(2010, 5, 20), rooms: 14, basePrice: 85),
                DemoHotel("Carbonero Común Palace", "Madrid", 5, HotelType.City, new DateOnly(2001, 9, 14), rooms: 13, basePrice: 170),
                DemoHotel("Refugio de la Grajilla", "Jaca", 3, HotelType.Mountain, new DateOnly(1980, 2, 1), rooms: 12, basePrice: 60),
                DemoHotel("Casa Rural La Oropéndola", "Jaén", 2, HotelType.Rural, new DateOnly(1998, 7, 23), rooms: 11, basePrice: 45, active: false),
                DemoHotel("Gran Hotel Flamenco Rosa", "Cádiz", 5, HotelType.Beach, new DateOnly(2016, 4, 1), rooms: 11, basePrice: 155),
                DemoHotel("Hotel Cigüeña Blanca", "Cáceres", 4, HotelType.City, new DateOnly(2007, 3, 3), rooms: 10, basePrice: 90),
                DemoHotel("Mirador del Quebrantahuesos", "Benasque", 4, HotelType.Mountain, new DateOnly(2013, 12, 5), rooms: 9, basePrice: 105),
                DemoHotel("Hostal El Martín Pescador", "Sevilla", 2, HotelType.City, new DateOnly(1995, 6, 18), rooms: 8, basePrice: 50),
                DemoHotel("Posada de la Abubilla", "Albarracín", 3, HotelType.Rural, new DateOnly(2019, 10, 12), rooms: 7, basePrice: 65),
                DemoHotel("Albergue El Petirrojo", "Sallent de Gállego", 1, HotelType.Mountain, new DateOnly(2022, 5, 30), rooms: 5, basePrice: 35)
            );
            context.SaveChanges(); // guarda los hoteles y también sus habitaciones
        }

        Console.WriteLine($"Hoteles en la base de datos: {context.Hotels.Count()}");
        Console.WriteLine($"Habitaciones en la base de datos: {context.Rooms.Count()}");
    }

    // crea un hotel con sus habitaciones: 4 por planta (101-104, 201-204...)
    private static Hotel DemoHotel(
        string name,
        string city,
        int stars,
        HotelType type,
        DateOnly openingDate,
        int rooms,
        double basePrice,
        bool active = true)
    {
        var hotel = new Hotel
        {
            Name = name,
            City = city,
            Stars = stars,
            HotelType = type,
            OpeningDate = openingDate,
            Active = active
        };

        // capacidades que se van repitiendo
        int[] capacities = [2, 2, 1, 3, 2, 4];

        for (var i = 0; i < rooms; i++)
        {
            var floor = i / 4 + 1;
            var capacity = capacities[i % capacities.Length];

            hotel.Rooms.Add(new Room
            {
                Number = $"{floor}0{i % 4 + 1}",
                Capacity = capacity,
                // más cara cuantas más personas y cuanto más alta la planta
                Price = basePrice + (capacity - 2) * 15 + (floor - 1) * 5,
                Available = i % 5 != 1 // una de cada cinco está ocupada
            });
        }

        hotel.AveragePrice = Math.Round(hotel.Rooms.Average(r => r.Price));
        return hotel;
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

    private static async Task CreateDemoUserAsync(
        UserManager<ApplicationUser> userManager,
        string username,
        string email,
        string displayName,
        string password,
        string role,
        bool isActive = true)
    {
        var user = new ApplicationUser { UserName = username, Email = email, DisplayName = displayName, IsActive = isActive };
        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException($"No se pudo crear el usuario demo {username}.");
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException($"No se pudo asignar el rol {role} a {username}.");
        }
    }
}