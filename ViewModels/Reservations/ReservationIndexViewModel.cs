using hoteles.Models;

namespace hoteles.ViewModels.Reservations;

// filtros y resultados del listado de reservas
public class ReservationIndexViewModel
{
    public List<Reservation> Reservations { get; set; } = new();
    public int? HotelId { get; set; }
    public ReservationStatus? Status { get; set; }
    public bool Mine { get; set; } // para el administrador: solo las suyas
}
