using System.ComponentModel.DataAnnotations;
using hoteles.Models;

namespace hoteles.ViewModels.Users;

// lo que un administrador puede cambiar de una cuenta
public class EditUserViewModel
{
    [Required]
    public string Id { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre visible es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre visible no puede superar los {1} caracteres.")]
    [Display(Name = "Nombre visible")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "Escribe un email válido.")]
    public string Email { get; set; } = string.Empty;

    // vacío = no se cambia la contraseña
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre {2} y {1} caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña (opcional)")]
    public string? NewPassword { get; set; }

    [Required]
    [Display(Name = "Rol")]
    public string Role { get; set; } = RoleNames.User;

    [Display(Name = "Cuenta activa")]
    public bool IsActive { get; set; }
}
