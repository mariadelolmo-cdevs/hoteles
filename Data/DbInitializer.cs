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

        // crear hoteles demo con sus habitaciones, reseñas y reservas
        if (!context.Hotels.Any()) // se ejecuta si la tabla Hotels está vacío
        {
            // los primeros hoteles tienen más habitaciones y los últimos menos
            Hotel[] hotels =
            [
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
            ];
            context.Hotels.AddRange(hotels);

            AddDemoReviews(hotels, userManager);
            AddDemoReservations(context, hotels, userManager);

            context.SaveChanges(); // guarda los hoteles y también sus habitaciones, reseñas y reservas
        }

        Console.WriteLine($"Hoteles en la base de datos: {context.Hotels.Count()}");
        Console.WriteLine($"Habitaciones en la base de datos: {context.Rooms.Count()}");
        Console.WriteLine($"Reseñas en la base de datos: {context.Reviews.Count()}");
        Console.WriteLine($"Reservas en la base de datos: {context.Reservations.Count()}");
    }

    // reservas de ejemplo: las fechas son relativas a hoy, así siempre hay pasadas y futuras
    private static void AddDemoReservations(
        ApplicationDbContext context,
        Hotel[] hotels,
        UserManager<ApplicationUser> userManager)
    {
        var users = userManager.Users.ToDictionary(u => u.UserName!, u => u.Id);
        var today = DateOnly.FromDateTime(DateTime.Today);

        // hotel y habitación = posición en las listas demo; startsIn = días desde hoy hasta la entrada
        void Add(int hotel, int room, string username, int startsIn, int nights, int guests, bool cancelled = false)
        {
            if (!users.TryGetValue(username, out var userId))
            {
                return;
            }

            var demoRoom = hotels[hotel].Rooms[room];
            context.Reservations.Add(new Reservation
            {
                Room = demoRoom,
                UserId = userId,
                CheckIn = today.AddDays(startsIn),
                CheckOut = today.AddDays(startsIn + nights),
                Guests = guests,
                PricePerNight = demoRoom.Price,
                TotalPrice = demoRoom.Price * nights,
                Status = cancelled ? ReservationStatus.Cancelled : ReservationStatus.Confirmed,
                // reservada 20 días antes de entrar, y nunca en el futuro
                CreatedAt = DateTime.Today.AddDays(Math.Min(startsIn, 0) - 20)
            });
        }

        // pasadas
        Add(0, 0, "user", startsIn: -40, nights: 3, guests: 2);
        Add(1, 2, "abubilla", startsIn: -25, nights: 2, guests: 1);
        Add(2, 3, "jilguero", startsIn: -12, nights: 4, guests: 3);
        // en curso
        Add(4, 0, "abubilla", startsIn: -1, nights: 3, guests: 2);
        // futuras
        Add(0, 0, "jilguero", startsIn: 5, nights: 4, guests: 2);
        Add(0, 2, "user", startsIn: 12, nights: 2, guests: 1);
        Add(5, 5, "user", startsIn: 30, nights: 5, guests: 4);
        Add(6, 3, "abubilla", startsIn: 45, nights: 7, guests: 2);
        Add(8, 0, "jilguero", startsIn: 8, nights: 2, guests: 2);
        // cancelada
        Add(1, 0, "user", startsIn: 20, nights: 3, guests: 2, cancelled: true);
    }

    // reseñas de ejemplo, escritas por los usuarios demo (el último hotel se queda sin ninguna)
    private static void AddDemoReviews(Hotel[] hotels, UserManager<ApplicationUser> userManager)
    {
        var authors = userManager.Users.ToDictionary(u => u.UserName!, u => u.Id);

        // hotel = posición en la lista de hoteles demo
        void Add(int hotel, string username, int rating, int month, int day, string comment)
        {
            if (authors.TryGetValue(username, out var userId))
            {
                hotels[hotel].Reviews.Add(new Review
                {
                    UserId = userId,
                    Rating = rating,
                    Date = new DateTime(2026, month, day),
                    Comment = comment
                });
            }
        }

        Add(0, "user", 5, 9, 3, "Desde la habitación se oye el mar. El desayuno, estupendo.");
        Add(0, "abubilla", 4, 10, 11, "Muy cerca de la playa y el personal muy amable. El aparcamiento es pequeño.");
        Add(0, "jilguero", 5, 11, 2, "Repetiremos sin duda.");
        Add(1, "jilguero", 5, 8, 21, "Un lujo en pleno centro. La cama, comodísima.");
        Add(1, "abubilla", 3, 10, 5, "Bonito, pero caro para lo que ofrece. Se oye el tráfico.");
        Add(1, "user", 4, 11, 18, "Muy bien situado para recorrer Madrid andando.");
        Add(2, "user", 4, 7, 29, "Perfecto para salir de excursión. Chimenea en el salón.");
        Add(2, "vencejo", 2, 9, 14, "La calefacción tardó en arrancar y pasamos frío la primera noche.");
        Add(2, "abubilla", 5, 11, 7, "Las vistas al amanecer lo merecen todo.");
        Add(3, "jilguero", 3, 6, 12, "Casa con encanto entre olivos, aunque le hace falta una reforma.");
        Add(3, "user", 4, 7, 1, "Tranquilidad absoluta y buen aceite en el desayuno.");
        Add(4, "abubilla", 5, 8, 9, "La piscina de la azotea es espectacular.");
        Add(4, "jilguero", 5, 9, 26, "Trato excelente y habitaciones enormes.");
        Add(4, "user", 4, 11, 20, "Muy recomendable fuera de temporada.");
        Add(5, "vencejo", 4, 5, 30, "Se ven las cigüeñas desde la ventana. Muy limpio.");
        Add(5, "jilguero", 3, 10, 17, "Correcto, sin más. La conexión wifi falla a ratos.");
        Add(6, "abubilla", 5, 8, 2, "El mejor sitio para ver el Pirineo. Volveremos en invierno.");
        Add(6, "user", 5, 10, 23, "Cena casera muy buena y guías para las rutas.");
        Add(7, "jilguero", 2, 9, 8, "Habitación pequeña y con ruido hasta tarde.");
        Add(7, "abubilla", 3, 11, 12, "Barato y céntrico. No pidas mucho más.");
        Add(8, "user", 5, 6, 19, "Un pueblo precioso y una posada a su altura.");
        Add(8, "jilguero", 4, 11, 25, "Muy acogedor. Las escaleras son empinadas.");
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
                Available = i % 5 != 1 // una de cada cinco no admite reservas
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