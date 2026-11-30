using hoteles.Models;
using hoteles.Services;
using hoteles.Utilities;
using hoteles.ViewModels.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace hoteles.Controllers;

// perfil del usuario que ha iniciado sesión: el id sale siempre de la sesión, nunca de la URL
[Authorize]
public class ProfileController : Controller
{
    private readonly UserService userService;
    private readonly UserManager<ApplicationUser> userManager;
    private readonly SignInManager<ApplicationUser> signInManager;

    public ProfileController(
        UserService userService,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        this.userService = userService;
        this.userManager = userManager;
        this.signInManager = signInManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await userService.GetProfileAsync(User.GetRequiredUserId());
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound();
        }

        return View(new ProfileEditViewModel
        {
            DisplayName = user.DisplayName ?? user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            CurrentAvatarFileName = user.AvatarFileName
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ProfileEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await RestoreAvatarAsync(model);
            return View(model);
        }

        var result = await userService.UpdateProfileAsync(User.GetRequiredUserId(), model);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            await RestoreAvatarAsync(model);
            return View(model);
        }

        TempData["Message"] = "Perfil actualizado correctamente.";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await userService.ChangePasswordAsync(User.GetRequiredUserId(), model);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return View(model);
        }

        // renueva la cookie para no cerrar la sesión actual; las demás sesiones sí se cierran
        var user = await userManager.GetUserAsync(User);
        await signInManager.RefreshSignInAsync(user!);

        TempData["Message"] = "Contraseña cambiada correctamente.";
        return RedirectToAction("Index");
    }

    // al volver a mostrar el formulario, el avatar actual se lee de la base de datos
    private async Task RestoreAvatarAsync(ProfileEditViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        model.CurrentAvatarFileName = user?.AvatarFileName;
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
