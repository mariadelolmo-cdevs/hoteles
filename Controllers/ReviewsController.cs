using hoteles.Data;
using hoteles.Models;
using hoteles.Services;
using hoteles.Utilities;
using hoteles.ViewModels.Reviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace hoteles.Controllers;

// cualquiera lee; un usuario registrado escribe; solo el autor edita; borran el autor o un administrador
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext context;

    private readonly ImageStorage images;

    public ReviewsController(ApplicationDbContext context, ImageStorage images)
    {
        this.context = context;
        this.images = images;
    }

    // GET /Reviews?hotelId=1&rating=5&mine=true
    public IActionResult Index(int? hotelId, int? rating, bool mine)
    {
        var query = context.Reviews
            .Include(r => r.Hotel)
            .Include(r => r.User)
            .AsQueryable();

        if (hotelId != null)
        {
            query = query.Where(r => r.HotelId == hotelId);
        }

        if (rating != null)
        {
            query = query.Where(r => r.Rating == rating);
        }

        // "mis reseñas" solo tiene sentido con sesión iniciada
        if (mine)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Challenge(); // lleva a la página de login
            }

            var userId = User.GetRequiredUserId();
            query = query.Where(r => r.UserId == userId);
        }

        LoadHotels();
        return View(new ReviewIndexViewModel
        {
            Reviews = query.OrderByDescending(r => r.Date).ThenByDescending(r => r.Id).ToList(),
            HotelId = hotelId,
            Rating = rating,
            Mine = mine
        });
    }

    public IActionResult Details(int id)
    {
        var review = context.Reviews
            .Include(r => r.Hotel)
            .Include(r => r.User)
            .FirstOrDefault(r => r.Id == id);

        if (review == null)
        {
            return NotFound();
        }

        return View(review);
    }

    [Authorize]
    [HttpGet]
    public IActionResult Create(int? hotelId) // GET /Reviews/Create?hotelId=1
    {
        var model = new ReviewFormViewModel { HotelId = hotelId ?? 0 };

        LoadHotels();
        return View("Form", model);
    }

    [Authorize]
    [HttpGet]
    public IActionResult Edit(int id)
    {
        var review = context.Reviews.Include(r => r.Hotel).FirstOrDefault(r => r.Id == id);
        if (review == null)
        {
            return NotFound();
        }

        if (!User.IsAuthorOf(review))
        {
            return Forbid();
        }

        return View("Form", new ReviewFormViewModel
        {
            Id = review.Id,
            HotelId = review.HotelId,
            HotelName = review.Hotel?.Name,
            Rating = review.Rating,
            Comment = review.Comment,
            CurrentImageFileName = review.ImageFileName
        });
    }

    [Authorize]
    [HttpPost]
    public IActionResult Save(ReviewFormViewModel model)
    {
        Review? review = null;
        if (model.Id != 0)
        {
            review = context.Reviews.Find(model.Id);
            if (review == null)
            {
                return NotFound();
            }

            if (!User.IsAuthorOf(review))
            {
                return Forbid();
            }

            // el hotel de una reseña no se puede cambiar
            model.HotelId = review.HotelId;
            ModelState.Remove(nameof(model.HotelId));
        }
        else if (model.HotelId > 0 && !context.Hotels.Any(h => h.Id == model.HotelId))
        {
            ModelState.AddModelError(nameof(model.HotelId), "El hotel seleccionado no existe.");
        }

        var oldImage = review?.ImageFileName;
        var imageFileName = model.RemoveImage ? null : oldImage;

        // la imagen se guarda solo si lo demás es válido
        if (ModelState.IsValid && model.Image != null)
        {
            var upload = images.Save(model.Image, ImageFolder.Reviews);
            if (upload.Succeeded)
            {
                imageFileName = upload.FileName;
            }
            else
            {
                ModelState.AddModelError(string.Empty, upload.Error!);
            }
        }

        if (!ModelState.IsValid)
        {
            model.HotelName = context.Hotels.Find(model.HotelId)?.Name;
            model.CurrentImageFileName = oldImage;
            LoadHotels();
            return View("Form", model);
        }

        if (review == null)
        {
            // autor y fecha salen del servidor, nunca del formulario
            review = new Review
            {
                HotelId = model.HotelId,
                UserId = User.GetRequiredUserId(),
                Date = DateTime.Now
            };
            context.Reviews.Add(review);
        }

        review.Rating = model.Rating;
        review.Comment = model.Comment.Trim();
        review.ImageFileName = imageFileName;
        context.SaveChanges();

        // la foto anterior se borra después de guardar
        if (oldImage != imageFileName)
        {
            images.Delete(oldImage, ImageFolder.Reviews);
        }

        TempData["Message"] = model.Id == 0 ? "Gracias por tu reseña." : "Reseña actualizada.";
        return RedirectToAction("Details", "Hotels", new { id = review.HotelId });
    }

    [Authorize]
    [HttpPost]
    public IActionResult Delete(int id)
    {
        var review = context.Reviews.Find(id);
        if (review == null)
        {
            return NotFound();
        }

        if (!User.IsAuthorOf(review) && !User.IsInRole(RoleNames.Admin))
        {
            return Forbid();
        }

        context.Reviews.Remove(review);
        context.SaveChanges();
        images.Delete(review.ImageFileName, ImageFolder.Reviews);

        TempData["Message"] = "Reseña borrada.";
        return RedirectToAction("Details", "Hotels", new { id = review.HotelId });
    }

    // lista de hoteles para los desplegables
    private void LoadHotels()
    {
        var hotels = context.Hotels.OrderBy(h => h.Name).ToList();
        ViewBag.Hotels = new SelectList(hotels, "Id", "Name");
    }
}
