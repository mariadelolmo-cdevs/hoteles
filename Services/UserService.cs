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
    private readonly ImageStorage images;

    public UserService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ImageStorage images)
    {
        this.context = context;
        this.userManager = userManager;
        this.roleManager = roleManager;
        this.images = images;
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

        var oldAvatar = user.AvatarFileName;
        string? newAvatar = null;
        if (model.Avatar != null)
        {
            var upload = images.Save(model.Avatar, ImageFolder.Avatars);
            if (!upload.Succeeded)
            {
                return Failure(upload.Error!);
            }

            newAvatar = upload.FileName;
        }

        user.DisplayName = model.DisplayName.Trim();
        user.Email = model.Email.Trim();
        if (newAvatar != null)
        {
            user.AvatarFileName = newAvatar;
        }
        else if (model.RemoveAvatar)
        {
            user.AvatarFileName = null;
        }

        var result = await SaveAsync(user);
        if (!result.Succeeded)
        {
            images.Delete(newAvatar, ImageFolder.Avatars); // no se ha guardado: sobra el archivo
        }
        else if (oldAvatar != user.AvatarFileName)
        {
            images.Delete(oldAvatar, ImageFolder.Avatars);
        }

        return result;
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

        // la imagen se guarda antes: si no es válida, no se crea la cuenta
        if (model.Avatar != null)
        {
            var upload = images.Save(model.Avatar, ImageFolder.Avatars);
            if (!upload.Succeeded)
            {
                return Failure(upload.Error!);
            }

            user.AvatarFileName = upload.FileName;
        }

        var result = await userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            result = await userManager.AddToRoleAsync(user, model.Role);
            if (!result.Succeeded)
            {
                await userManager.DeleteAsync(user);
            }
        }

        if (!result.Succeeded)
        {
            images.Delete(user.AvatarFileName, ImageFolder.Avatars);
        }

        return result;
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

        if (context.Reviews.Any(r => r.UserId == id) || context.Reservations.Any(r => r.UserId == id))
        {
            return Failure("Este usuario tiene reseñas o reservas y no se puede borrar. Desactívalo en su lugar.");
        }

        var result = await userManager.DeleteAsync(user);
        if (result.Succeeded)
        {
            images.Delete(user.AvatarFileName, ImageFolder.Avatars);
        }

        return result;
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
