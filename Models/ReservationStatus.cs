using System.ComponentModel.DataAnnotations;

namespace hoteles.Models;

public enum ReservationStatus
{
    [Display(Name = "Confirmada")]
    Confirmed,

    [Display(Name = "Cancelada")]
    Cancelled
}
