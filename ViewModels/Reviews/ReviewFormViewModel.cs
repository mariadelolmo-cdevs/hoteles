using System.ComponentModel.DataAnnotations;

namespace hoteles.ViewModels.Reviews;

// solo lo que puede escribir el usuario: el autor y la fecha los pone el servidor
public class ReviewFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un hotel.")]
    [Display(Name = "Hotel")]
    public int HotelId { get; set; }

    [Range(1, 5, ErrorMessage = "La puntuación debe estar entre {1} y {2}.")]
    [Display(Name = "Puntuación")]
    public int Rating { get; set; } = 5;

    [Required(ErrorMessage = "Escribe un comentario.")]
    [StringLength(1000, ErrorMessage = "El comentario no puede superar los {1} caracteres.")]
    [Display(Name = "Comentario")]
    public string Comment { get; set; } = string.Empty;

    // foto nueva (opcional)
    [Display(Name = "Foto (opcional)")]
    public IFormFile? Image { get; set; }

    public bool RemoveImage { get; set; }

    // solo para mostrarlos al editar: al guardar no se usan
    public string? HotelName { get; set; }
    public string? CurrentImageFileName { get; set; }
}
