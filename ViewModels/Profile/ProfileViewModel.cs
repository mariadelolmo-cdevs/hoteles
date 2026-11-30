using hoteles.Models;

namespace hoteles.ViewModels.Profile;

// datos que se muestran en la ficha de una cuenta
public class ProfileViewModel
{
    public ApplicationUser User { get; set; } = new();
    public string Role { get; set; } = RoleNames.User;
}
