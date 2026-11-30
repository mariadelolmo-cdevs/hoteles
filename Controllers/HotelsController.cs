using hoteles.Data;
using hoteles.Models;
using hoteles.Services;
using hoteles.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace hoteles.Controllers;

public class HotelsController : Controller
{
    private readonly ApplicationDbContext context;

    private readonly ImageStorage images;

    public HotelsController(ApplicationDbContext context, ImageStorage images)
    {
        this.context = context;
        this.images = images;
    }

    // listar hoteles con filtros opcionales
    public IActionResult Index(string? search, HotelType? hotelType) // GET /Hotels?search=lav&hotelType=Beach
    {
        var query = context.Hotels
            .Include(h => h.Reviews) // para mostrar la valoración media
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(h => h.Name.ToLower().Contains(search.ToLower()));
        }

        if (hotelType != null)
        {
            query = query.Where(h => h.HotelType == hotelType);
        }

        ViewBag.Search = search;
        ViewBag.HotelType = hotelType;

        var hoteles = query.OrderBy(h => h.Name).ToList();
        return View(hoteles);
    }

    // detalle de un hotel
    public IActionResult Details(int id)
    {
        var hotel = context.Hotels
            .Include(h => h.Rooms) // carga también las habitaciones del hotel
            .Include(h => h.Reviews).ThenInclude(r => r.User) // y las reseñas con su autor
            .FirstOrDefault(h => h.Id == id);
        
        // si no existe el hotel
        if (hotel == null)
        {
            return NotFound();
        }

        var viewModel = new HotelDetailsViewModel
        {
            Hotel = hotel,
            TotalRooms = hotel.Rooms.Count,
            AvailableRooms = hotel.Rooms.Count(r => r.Available),
            MinPrice = hotel.Rooms.Count > 0 ? hotel.Rooms.Min(r => r.Price) : null,
            AverageRating = hotel.Reviews.Count > 0 ? hotel.Reviews.Average(r => r.Rating) : null
        };

        return View(viewModel);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public IActionResult Create()
    {
        var hotel = new Hotel { Active = true };

        return View("Form", hotel);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public IActionResult Edit(int id)
    {
        var hotel = context.Hotels.Find(id);

        if (hotel == null)
        {
            return NotFound();
        }

        return View("Form", hotel);
    }
    
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    // [Bind]: solo estos campos, para que desde el formulario no se puedan colar habitaciones ni reseñas
    public IActionResult Save(
        [Bind("Id,Name,City,Stars,AveragePrice,Active,OpeningDate,HotelType")] Hotel hotel,
        IFormFile? image,
        bool removeImage)
    {
        // el hotel tal como está guardado (null si es nuevo)
        var saved = context.Hotels.AsNoTracking().FirstOrDefault(h => h.Id == hotel.Id);
        if (hotel.Id != 0 && saved == null)
        {
            return NotFound();
        }

        // el nombre de la foto nunca se toma del formulario: manda el de la base de datos
        var oldImage = saved?.ImageFileName;
        hotel.ImageFileName = oldImage;

        if (!ModelState.IsValid)
        {
            return View("Form", hotel);
        }

        if (image != null)
        {
            var upload = images.Save(image, ImageFolder.Hotels);
            if (!upload.Succeeded)
            {
                ModelState.AddModelError(string.Empty, upload.Error!);
                return View("Form", hotel);
            }

            hotel.ImageFileName = upload.FileName;
        }
        else if (removeImage)
        {
            hotel.ImageFileName = null;
        }

        if (hotel.Id == 0)
        {
            context.Hotels.Add(hotel);
        }
        else
        {
            context.Hotels.Update(hotel);
        }

        context.SaveChanges();

        // la foto anterior se borra después de guardar: si la base de datos falla, no se pierde
        if (oldImage != hotel.ImageFileName)
        {
            images.Delete(oldImage, ImageFolder.Hotels);
        }

        TempData["Message"] = "Hotel guardado correctamente.";
        return RedirectToAction("Details", new { id = hotel.Id });
    }

    // desactivar un hotel (borrado lógico)
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Deactivate(int id)
    {
        var hotel = context.Hotels.Find(id);
        
        if (hotel == null)
        {
            return NotFound();
        }

        hotel.Active = false;
        context.SaveChanges();

        TempData["Message"] = "Hotel desactivado.";
        return RedirectToAction("Details", new {id});
    }

    // borrar un hotel (borrado real)
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var hotel = context.Hotels.Find(id);
        if (hotel == null)
        {
            return NotFound();
        }

        // las reservas son historial: un hotel con reservas se desactiva, no se borra
        if (context.Reservations.Any(r => r.Room!.HotelId == id))
        {
            TempData["Error"] = "No se puede borrar un hotel con reservas. Desactívalo en su lugar.";
            return RedirectToAction("Details", new { id });
        }

        // las habitaciones y reseñas se borran en cascada en la base de datos:
        // hay que apuntar antes sus fotos para borrar también los archivos
        var roomImages = context.Rooms.Where(r => r.HotelId == id).Select(r => r.ImageFileName).ToList();
        var reviewImages = context.Reviews.Where(r => r.HotelId == id).Select(r => r.ImageFileName).ToList();

        context.Hotels.Remove(hotel);
        context.SaveChanges();

        images.Delete(hotel.ImageFileName, ImageFolder.Hotels);
        roomImages.ForEach(fileName => images.Delete(fileName, ImageFolder.Rooms));
        reviewImages.ForEach(fileName => images.Delete(fileName, ImageFolder.Reviews));

        TempData["Message"] = "Hotel borrado.";
        return RedirectToAction("Index");
    }
}
