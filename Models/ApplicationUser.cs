using Microsoft.AspNetCore.Identity;

namespace hoteles.Models;

// Usuario de la aplicación. Identity ya aporta nombre de usuario, email, contraseña y roles.
public class ApplicationUser : IdentityUser
{
    // nombre que se muestra en la web (puede ser distinto del usuario de login)
    public string? DisplayName { get; set; }

    // fecha de alta de la cuenta
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // permite desactivar una cuenta sin borrarla
    public bool IsActive { get; set; } = true;
}
