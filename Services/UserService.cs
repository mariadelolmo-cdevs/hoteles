using hoteles.Data;
using hoteles.Models;
using hoteles.ViewModels.Profile;
using hoteles.ViewModels.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace hoteles.Services;

// operaciones sobre usuarios que comparten el perfil y la administración
public class UserService
{
    private readonly ApplicationDbContext context;
    private readonly UserManager<ApplicationUser> userManager;
    private readonly RoleManager<IdentityRole> roleManager;

    public UserService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        this.context = context;
        this.userManager = userManager;
        this.roleManager = roleManager;
    }

    public async Task<List<ProfileViewModel>> SearchAsync(string? search)
    {
        var query = context.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(u =>
                EF.Functions.Like(u.UserName!, pattern) ||
                EF.Functions.Like(u.Email!, pattern) ||
                EF.Functions.Like(u.DisplayName!, pattern));
        }

        var rows = new List<ProfileViewModel>();
        foreach (var user in query.OrderBy(u => u.UserName).ToList())
        {
            rows.Add(new ProfileViewModel { User = user, Role = await GetRoleAsync(user) });
        }

        return rows;
    }

    public async Task<ProfileViewModel?> GetProfileAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user == null)
        {
            return null;
        }

        return new ProfileViewModel { User = user, Role = await GetRoleAsync(user) };
    }

    // el usuario cambia sus propios datos
    public async Task<IdentityResult> UpdateProfileAsync(string id, ProfileEditViewModel model)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user == null)
        {
            return Failure("El usuario no existe.");
        }

        user.DisplayName = model.DisplayName.Trim();
        user.Email = model.Email.Trim();

        return await SaveAsync(user);
    }

    public async Task<IdentityResult> ChangePasswordAsync(string id, ChangePasswordViewModel model)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user == null)
        {
            return Failure("El usuario no existe.");
        }

        return await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
    }

    public async Task<IdentityResult> CreateAsync(CreateUserViewModel model)
    {
        if (!await roleManager.RoleExistsAsync(model.Role))
        {
            return Failure("El rol seleccionado no existe.");
        }

        var user = new ApplicationUser
        {
            UserName = model.Username.Trim(),
            Email = model.Email.Trim(),
            DisplayName = model.DisplayName.Trim(),
            IsActive = model.IsActive
        };

        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            return result;
        }

        var roleResult = await userManager.AddToRoleAsync(user, model.Role);
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
        }

        return roleResult;
    }

    // un administrador cambia una cuenta
    public async Task<IdentityResult> UpdateAsync(EditUserViewModel model, string currentAdminId)
    {
        if (!await roleManager.RoleExistsAsync(model.Role))
        {
            return Failure("El rol seleccionado no existe.");
        }

        // así siempre queda al menos un administrador activo
        if (model.Id == currentAdminId && (model.Role != RoleNames.Admin || !model.IsActive))
        {
            return Failure("No puedes quitarte el rol de administrador ni desactivar tu propia cuenta.");
        }

        var user = await userManager.FindByIdAsync(model.Id);
        if (user == null)
        {
            return Failure("El usuario no existe.");
        }

        var changePassword = !string.IsNullOrWhiteSpace(model.NewPassword);

        // la contraseña se valida ANTES de guardar nada, para no dejar cambios a medias
        if (changePassword)
        {
            foreach (var validator in userManager.PasswordValidators)
            {
                var validation = await validator.ValidateAsync(userManager, user, model.NewPassword);
                if (!validation.Succeeded)
                {
                    return validation;
                }
            }
        }

        user.DisplayName = model.DisplayName.Trim();
        user.Email = model.Email.Trim();
        user.IsActive = model.IsActive;

        var result = await SaveAsync(user);
        if (!result.Succeeded)
        {
            return result;
        }

        if (changePassword)
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            result = await userManager.ResetPasswordAsync(user, token, model.NewPassword!);
            if (!result.Succeeded)
            {
                return result;
            }
        }

        // cada usuario tiene un único rol
        var currentRoles = await userManager.GetRolesAsync(user);
        if (currentRoles.Count == 1 && currentRoles[0] == model.Role)
        {
            return IdentityResult.Success;
        }

        result = await userManager.RemoveFromRolesAsync(user, currentRoles);
        if (!result.Succeeded)
        {
            return result;
        }

        return await userManager.AddToRoleAsync(user, model.Role);
    }

    public async Task<IdentityResult> DeleteAsync(string id, string currentAdminId)
    {
        // como no puedes borrarte a ti mismo, siempre queda al menos un administrador
        if (id == currentAdminId)
        {
            return Failure("No puedes eliminar tu propia cuenta.");
        }

        var user = await userManager.FindByIdAsync(id);
        if (user == null)
        {
            return Failure("El usuario no existe.");
        }

        return await userManager.DeleteAsync(user);
    }

    // UpdateAsync comprueba, entre otras cosas, que el email no esté repetido
    private async Task<IdentityResult> SaveAsync(ApplicationUser user)
    {
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            // descarta los cambios no guardados: si no, el menú mostraría el nombre rechazado
            await context.Entry(user).ReloadAsync();
        }

        return result;
    }

    private async Task<string> GetRoleAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return roles.FirstOrDefault() ?? RoleNames.User;
    }

    private static IdentityResult Failure(string message)
    {
        return IdentityResult.Failed(new IdentityError { Description = message });
    }
}
