using hoteles.ViewModels.Profile;

namespace hoteles.ViewModels.Users;

// buscador y resultados del listado de usuarios
public class UserIndexViewModel
{
    public string? Search { get; set; }
    public List<ProfileViewModel> Users { get; set; } = new();
}
