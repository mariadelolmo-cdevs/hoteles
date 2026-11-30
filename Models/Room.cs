using System.ComponentModel.DataAnnotations;

namespace hoteles.Models;

public class Room
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El número es obligatorio.")]
    [StringLength(10, ErrorMessage = "El número no puede superar los {1} caracteres.")]
    public string Number { get; set; } = string.Empty;

    [Required(ErrorMessage = "La capacidad es obligatoria.")]
    [Range(1, 20, ErrorMessage = "La capacidad debe estar entre {1} y {2} personas.")]
    public int Capacity { get; set; }

    [Required(ErrorMessage = "El precio es obligatorio.")]
    [Range(0, 10000, ErrorMessage = "El precio debe estar entre {1} y {2}.")]
    public double Price { get; set; }

    public bool Available { get; set; } // disponible

    // nombre del archivo de la foto, guardada en wwwroot/uploads/rooms
    public string? ImageFileName { get; set; }

    // UNA Habitación pertenece a UN Hotel
    // esto será una columna en la tabla Rooms de base de datos
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un hotel.")]
    public int HotelId { get; set; } // clave foránea (ES una COLUMNA)

    // esto no aparecerá en la tabla de BBDD
    public Hotel? Hotel { get; set; } // propiedad de navegación (NO es una COLUMNA)
}
