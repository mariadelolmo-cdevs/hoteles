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
}
