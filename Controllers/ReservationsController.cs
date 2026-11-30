using hoteles.Data;
using hoteles.Models;
using hoteles.Utilities;
using hoteles.ViewModels.Reservations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace hoteles.Controllers;

// cada usuario ve y gestiona sus reservas; el administrador, todas
[Authorize]
public class ReservationsController : Controller
{
    private const int MaxNights = 30;

    private readonly ApplicationDbContext context;

    public ReservationsController(ApplicationDbContext context)
    {
        this.context = context;
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public IActionResult Index(int? hotelId, ReservationStatus? status, bool mine)
    {
        var query = context.Reservations
            .Include(r => r.Room).ThenInclude(room => room!.Hotel)
            .Include(r => r.User)
            .AsQueryable();

        // un usuario normal solo ve las suyas, pida lo que pida
        if (mine || !User.IsInRole(RoleNames.Admin))
        {
            var userId = User.GetRequiredUserId();
            query = query.Where(r => r.UserId == userId);
        }

        if (hotelId != null)
        {
            query = query.Where(r => r.Room!.HotelId == hotelId);
        }

        if (status != null)
        {
            query = query.Where(r => r.Status == status);
        }

        ViewBag.Hotels = new SelectList(context.Hotels.OrderBy(h => h.Name).ToList(), "Id", "Name");

        return View(new ReservationIndexViewModel
        {
            Reservations = query.OrderByDescending(r => r.CheckIn).ThenByDescending(r => r.Id).ToList(),
            HotelId = hotelId,
            Status = status,
            Mine = mine
        });
    }

    public IActionResult Details(int id)
    {
        var reservation = FindWithDetails(id);
        if (reservation == null)
        {
            return NotFound();
        }

        if (!CanAccess(reservation))
        {
            return Forbid();
        }

        return View(reservation);
    }

    [HttpGet]
    public IActionResult Create(int roomId) // GET /Reservations/Create?roomId=1
    {
        var room = FindRoom(roomId);
        if (room == null)
        {
            return NotFound();
        }

        if (!IsBookable(room))
        {
            TempData["Error"] = "Esta habitación no admite reservas en este momento.";
            return RedirectToAction("Details", "Rooms", new { id = roomId });
        }

        var model = new ReservationFormViewModel
        {
            RoomId = roomId,
            CheckIn = Today.AddDays(1),
            CheckOut = Today.AddDays(2)
        };

        FillForm(model, room, room.Price);
        return View("Form", model);
    }

    [HttpGet]
    public IActionResult Edit(int id)
    {
        var reservation = context.Reservations.Find(id);
        if (reservation == null)
        {
            return NotFound();
        }

        if (!CanAccess(reservation))
        {
            return Forbid();
        }

        if (!reservation.CanBeModified(Today))
        {
            return NotModifiable(id);
        }

        var model = new ReservationFormViewModel
        {
            Id = reservation.Id,
            RoomId = reservation.RoomId,
            CheckIn = reservation.CheckIn,
            CheckOut = reservation.CheckOut,
            Guests = reservation.Guests
        };

        FillForm(model, FindRoom(reservation.RoomId)!, reservation.PricePerNight);
        return View("Form", model);
    }

    [HttpPost]
    public IActionResult Save(ReservationFormViewModel model)
    {
        // la transacción bloquea otras escrituras: dos personas no pueden reservar a la vez las mismas fechas
        using var transaction = context.Database.BeginTransaction();

        Reservation? reservation = null;
        if (model.Id != 0)
        {
            reservation = context.Reservations.Find(model.Id);
            if (reservation == null)
            {
                return NotFound();
            }

            if (!CanAccess(reservation))
            {
                return Forbid();
            }

            if (!reservation.CanBeModified(Today))
            {
                return NotModifiable(reservation.Id);
            }

            // la habitación de una reserva no se puede cambiar
            model.RoomId = reservation.RoomId;
            ModelState.Remove(nameof(model.RoomId));
        }

        var room = FindRoom(model.RoomId);
        if (room == null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            Validate(model, room);
        }

        var pricePerNight = reservation?.PricePerNight ?? room.Price;

        if (!ModelState.IsValid)
        {
            FillForm(model, room, pricePerNight);
            return View("Form", model);
        }

        if (reservation == null)
        {
            // usuario, precio, estado y fecha de creación los pone el servidor
            reservation = new Reservation
            {
                RoomId = room.Id,
                UserId = User.GetRequiredUserId(),
                PricePerNight = room.Price,
                Status = ReservationStatus.Confirmed,
                CreatedAt = DateTime.Now
            };
            context.Reservations.Add(reservation);
        }

        reservation.CheckIn = model.CheckIn!.Value;
        reservation.CheckOut = model.CheckOut!.Value;
        reservation.Guests = model.Guests;
        reservation.TotalPrice = Math.Round(reservation.Nights * reservation.PricePerNight, 2);

        context.SaveChanges();
        transaction.Commit();

        TempData["Message"] = model.Id == 0 ? "Reserva confirmada." : "Reserva actualizada.";
        return RedirectToAction("Details", new { id = reservation.Id });
    }

    // cancelar conserva la reserva en el historial y deja libres las fechas
    [HttpPost]
    public IActionResult Cancel(int id)
    {
        var reservation = context.Reservations.Find(id);
        if (reservation == null)
        {
            return NotFound();
        }

        if (!CanAccess(reservation))
        {
            return Forbid();
        }

        if (!reservation.CanBeModified(Today))
        {
            return NotModifiable(id);
        }

        reservation.Status = ReservationStatus.Cancelled;
        context.SaveChanges();

        TempData["Message"] = "Reserva cancelada.";
        return RedirectToAction("Details", new { id });
    }

    // borrado definitivo: solo el administrador
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    public IActionResult Delete(int id)
    {
        var reservation = context.Reservations.Find(id);
        if (reservation == null)
        {
            return NotFound();
        }

        context.Reservations.Remove(reservation);
        context.SaveChanges();

        TempData["Message"] = "Reserva borrada.";
        return RedirectToAction("Index");
    }

    private void Validate(ReservationFormViewModel model, Room room)
    {
        var checkIn = model.CheckIn!.Value;
        var checkOut = model.CheckOut!.Value;

        if (!IsBookable(room))
        {
            ModelState.AddModelError(string.Empty, "Esta habitación no admite reservas en este momento.");
        }

        if (checkIn < Today)
        {
            ModelState.AddModelError(nameof(model.CheckIn), "La entrada no puede ser anterior a hoy.");
        }

        if (checkOut <= checkIn)
        {
            ModelState.AddModelError(nameof(model.CheckOut), "La salida debe ser posterior a la entrada.");
        }
        else if (checkOut.DayNumber - checkIn.DayNumber > MaxNights)
        {
            ModelState.AddModelError(nameof(model.CheckOut), $"Se pueden reservar {MaxNights} noches como máximo.");
        }

        if (model.Guests > room.Capacity)
        {
            ModelState.AddModelError(nameof(model.Guests), $"La habitación admite {room.Capacity} personas como máximo.");
        }

        // dos reservas se solapan si cada una empieza antes de que termine la otra
        var overlaps = context.Reservations.Any(r =>
            r.RoomId == room.Id &&
            r.Id != model.Id &&
            r.Status == ReservationStatus.Confirmed &&
            r.CheckIn < checkOut &&
            r.CheckOut > checkIn);

        if (overlaps)
        {
            ModelState.AddModelError(string.Empty, "La habitación ya está reservada en esas fechas.");
        }
    }

    // datos que se muestran junto al formulario
    private void FillForm(ReservationFormViewModel model, Room room, double pricePerNight)
    {
        var today = Today;

        model.Room = room;
        model.PricePerNight = pricePerNight;
        model.BusyDates = context.Reservations
            .Where(r => r.RoomId == room.Id && r.Id != model.Id
                && r.Status == ReservationStatus.Confirmed && r.CheckOut > today)
            .OrderBy(r => r.CheckIn)
            .ToList();
    }

    private Room? FindRoom(int id) => context.Rooms.Include(r => r.Hotel).FirstOrDefault(r => r.Id == id);

    private static bool IsBookable(Room room) => room.Available && room.Hotel!.Active;

    private Reservation? FindWithDetails(int id) => context.Reservations
        .Include(r => r.Room).ThenInclude(room => room!.Hotel)
        .Include(r => r.User)
        .FirstOrDefault(r => r.Id == id);

    private bool CanAccess(Reservation reservation) =>
        reservation.UserId == User.GetRequiredUserId() || User.IsInRole(RoleNames.Admin);

    private IActionResult NotModifiable(int id)
    {
        TempData["Error"] = "Esta reserva ya no se puede cambiar ni cancelar.";
        return RedirectToAction("Details", new { id });
    }
}
