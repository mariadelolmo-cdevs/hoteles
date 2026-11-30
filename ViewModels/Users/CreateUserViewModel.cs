using System.ComponentModel.DataAnnotations;
using hoteles.Models;

namespace hoteles.ViewModels.Users;

// alta de una cuenta hecha por un administrador
public class CreateUserViewModel
{
    [Required(ErrorMessage = "El usuario es obligatorio.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "El usuario debe tener entre {2} y {1} caracteres.")]
    [Display(Name = "Usuario")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "Escribe un email válido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre visible es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre visible no puede superar los {1} caracteres.")]
    [Display(Name = "Nombre visible")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre {2} y {1} caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Rol")]
    public string Role { get; set; } = RoleNames.User;

    [Display(Name = "Cuenta activa")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Avatar (opcional)")]
    public IFormFile? Avatar { get; set; }
}
