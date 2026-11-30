using System.ComponentModel.DataAnnotations;

namespace hoteles.Models;

// reseña de un usuario sobre un hotel
public class Review
{
    public int Id { get; set; }

    [Required]
    [StringLength(1000)]
    public string Comment { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Rating { get; set; }

    public DateTime Date { get; set; }

    // foto opcional del autor, guardada en wwwroot/uploads/reviews
    public string? ImageFileName { get; set; }

    // UN Hotel puede tener MUCHAS reseñas
    public int HotelId { get; set; }
    public Hotel? Hotel { get; set; }

    // UN usuario puede escribir MUCHAS reseñas
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
}
