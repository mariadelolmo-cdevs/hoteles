using hoteles.Data;
using hoteles.Models;
using hoteles.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace hoteles.Controllers;

public class RoomsController : Controller
{
    private readonly ApplicationDbContext context;

    private readonly ImageStorage images;

    public RoomsController(ApplicationDbContext context, ImageStorage images)
    {
        this.context = context;
        this.images = images;
    }

    // listar todas las habitaciones, agrupadas visualmente por hotel
    public IActionResult Index()
    {
        var rooms = context.Rooms
            .Include(r => r.Hotel)
            .OrderBy(r => r.Hotel!.Name)
            .ThenBy(r => r.Number)
            .ToList();
        return View(rooms);
    }

    public IActionResult Details(int id)
    {
        var room = context.Rooms
            .Include(r => r.Hotel)
            .FirstOrDefault(r => r.Id == id);

        if (room == null)
        {
            return NotFound();
        }

        return View(room);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public IActionResult Create(int? hotelId) // GET /Rooms/Create?hotelId=1
    {
        var room = new Room { Available = true, Capacity = 2, HotelId = hotelId ?? 0 };

        LoadHotels();
        return View("Form", room);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public IActionResult Edit(int id)
    {
        var room = context.Rooms.Find(id);

        if (room == null)
        {
            return NotFound();
        }

        LoadHotels();
        return View("Form", room);
    }

    // [Bind]: solo se aceptan estos campos, para que desde el formulario no se pueda crear o cambiar un hotel
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    public IActionResult Save(
        [Bind("Id,Number,Capacity,Price,Available,HotelId")] Room room,
        IFormFile? image,
        bool removeImage)
    {
        // la habitación tal como está guardada (null si es nueva)
        var saved = context.Rooms.AsNoTracking().FirstOrDefault(r => r.Id == room.Id);
        if (room.Id != 0 && saved == null)
        {
            return NotFound();
        }

        // el nombre de la foto nunca se toma del formulario: manda el de la base de datos
        var oldImage = saved?.ImageFileName;
        room.ImageFileName = oldImage;

        if (ModelState.IsValid)
        {
            room.Number = room.Number.Trim();

            if (!context.Hotels.Any(h => h.Id == room.HotelId))
            {
                ModelState.AddModelError(nameof(Room.HotelId), "El hotel seleccionado no existe.");
            }
            else if (context.Reservations.Any(r => r.RoomId == room.Id && r.Room!.HotelId != room.HotelId))
            {
                // si no, las reservas hechas pasarían a ser de otro hotel
                ModelState.AddModelError(nameof(Room.HotelId), "Una habitación con reservas no se puede cambiar de hotel.");
            }
            else if (context.Rooms.Any(r => r.HotelId == room.HotelId && r.Number == room.Number && r.Id != room.Id))
            {
                ModelState.AddModelError(nameof(Room.Number), "Ese hotel ya tiene una habitación con este número.");
            }
        }

        // la imagen se guarda solo si lo demás es válido
        if (ModelState.IsValid && image != null)
        {
            var upload = images.Save(image, ImageFolder.Rooms);
            if (upload.Succeeded)
            {
                room.ImageFileName = upload.FileName;
            }
            else
            {
                ModelState.AddModelError(string.Empty, upload.Error!);
            }
        }
        else if (removeImage)
        {
            room.ImageFileName = null;
        }

        if (!ModelState.IsValid)
        {
            room.ImageFileName = oldImage; // el formulario sigue mostrando la foto guardada
            LoadHotels();
            return View("Form", room);
        }

        if (room.Id == 0)
        {
            context.Rooms.Add(room);
        }
        else
        {
            context.Rooms.Update(room);
        }

        context.SaveChanges();

        // la foto anterior se borra después de guardar
        if (oldImage != room.ImageFileName)
        {
            images.Delete(oldImage, ImageFolder.Rooms);
        }

        TempData["Message"] = "Habitación guardada correctamente.";
        return RedirectToAction("Details", new { id = room.Id });
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    public IActionResult Delete(int id)
    {
        var room = context.Rooms.Find(id);

        if (room == null)
        {
            return NotFound();
        }

        if (context.Reservations.Any(r => r.RoomId == id))
        {
            TempData["Error"] = "No se puede borrar una habitación con reservas. Márcala como no disponible.";
            return RedirectToAction("Details", new { id });
        }

        context.Rooms.Remove(room);
        context.SaveChanges();
        images.Delete(room.ImageFileName, ImageFolder.Rooms);

        TempData["Message"] = "Habitación borrada.";
        return RedirectToAction("Details", "Hotels", new { id = room.HotelId });
    }

    // lista de hoteles para el desplegable del formulario
    private void LoadHotels()
    {
        var hotels = context.Hotels.OrderBy(h => h.Name).ToList();
        ViewBag.Hotels = new SelectList(hotels, "Id", "Name");
    }
}
