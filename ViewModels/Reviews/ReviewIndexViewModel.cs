using hoteles.Models;

namespace hoteles.ViewModels.Reviews;

// filtros y resultados del listado de reseñas
public class ReviewIndexViewModel
{
    public List<Review> Reviews { get; set; } = new();
    public int? HotelId { get; set; }
    public int? Rating { get; set; }
    public bool Mine { get; set; } // solo las mías
}
