using System.ComponentModel.DataAnnotations;
using hoteles.Models;

namespace hoteles.ViewModels.Reservations;

public class ReservationFormViewModel
{
    // lo que escribe el usuario
    public int Id { get; set; }
    public int RoomId { get; set; }

    [Required(ErrorMessage = "Indica la fecha de entrada.")]
    [DataType(DataType.Date)]
    [Display(Name = "Entrada")]
    public DateOnly? CheckIn { get; set; }

    [Required(ErrorMessage = "Indica la fecha de salida.")]
    [DataType(DataType.Date)]
    [Display(Name = "Salida")]
    public DateOnly? CheckOut { get; set; }

    [Range(1, 20, ErrorMessage = "Indica cuántas personas se alojan.")]
    [Display(Name = "Huéspedes")]
    public int Guests { get; set; } = 1;

    // lo que solo se muestra (lo rellena el servidor)
    public Room? Room { get; set; }
    public double PricePerNight { get; set; }
    public List<Reservation> BusyDates { get; set; } = new();
}
