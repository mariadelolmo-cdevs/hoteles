using System.ComponentModel.DataAnnotations;

namespace hoteles.ViewModels.Account;

public class LoginViewModel
{
    [Required(ErrorMessage = "El usuario o email es obligatorio.")]
    [Display(Name = "Usuario o email")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Recordar sesión")]
    public bool RememberMe { get; set; }

    // página a la que volver después de iniciar sesión
    public string? ReturnUrl { get; set; }
}
