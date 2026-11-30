using System.ComponentModel.DataAnnotations;

namespace hoteles.ViewModels.Profile;

// lo que un usuario puede cambiar de su propia cuenta
public class ProfileEditViewModel
{
    [Required(ErrorMessage = "El nombre visible es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre visible no puede superar los {1} caracteres.")]
    [Display(Name = "Nombre visible")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "Escribe un email válido.")]
    public string Email { get; set; } = string.Empty;

    // imagen nueva (opcional)
    [Display(Name = "Avatar")]
    public IFormFile? Avatar { get; set; }

    [Display(Name = "Quitar el avatar actual")]
    public bool RemoveAvatar { get; set; }

    // solo para mostrarlo en el formulario: al guardar no se usa
    public string? CurrentAvatarFileName { get; set; }
}
