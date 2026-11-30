namespace hoteles.Models;

// reserva de una habitación entre una fecha de entrada y otra de salida
public class Reservation
{
    public int Id { get; set; }

    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; } // ese día la habitación ya queda libre
    public int Guests { get; set; }

    // precio por noche en el momento de reservar: no cambia aunque cambie el de la habitación
    public double PricePerNight { get; set; }
    public double TotalPrice { get; set; }

    public ReservationStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    public int RoomId { get; set; }
    public Room? Room { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    // propiedad calculada: no es una columna
    public int Nights => CheckOut.DayNumber - CheckIn.DayNumber;

    // se puede cambiar o cancelar mientras no haya pasado el día de entrada
    public bool CanBeModified(DateOnly today) => Status == ReservationStatus.Confirmed && CheckIn >= today;

    // texto que se muestra: además de confirmada o cancelada, indica si está en curso o terminada
    public string StateName(DateOnly today)
    {
        if (Status == ReservationStatus.Cancelled)
        {
            return "Cancelada";
        }

        if (CheckOut <= today)
        {
            return "Finalizada";
        }

        return CheckIn < today ? "En curso" : "Confirmada";
    }
}
