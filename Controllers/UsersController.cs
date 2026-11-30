using hoteles.Models;
using hoteles.Services;
using hoteles.Utilities;
using hoteles.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace hoteles.Controllers;

// administración de usuarios: solo para administradores
[Authorize(Roles = RoleNames.Admin)]
public class UsersController : Controller
{
    private readonly UserService userService;
    private readonly UserManager<ApplicationUser> userManager;
    private readonly SignInManager<ApplicationUser> signInManager;

    public UsersController(
        UserService userService,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        this.userService = userService;
        this.userManager = userManager;
        this.signInManager = signInManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        return View(new UserIndexViewModel
        {
            Search = search,
            Users = await userService.SearchAsync(search)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        var model = await userService.GetProfileAsync(id);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateUserViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await userService.CreateAsync(model);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return View(model);
        }

        TempData["Message"] = "Usuario creado correctamente.";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var profile = await userService.GetProfileAsync(id);
        if (profile == null)
        {
            return NotFound();
        }

        return View(new EditUserViewModel
        {
            Id = profile.User.Id,
            DisplayName = profile.User.DisplayName ?? profile.User.UserName ?? string.Empty,
            Email = profile.User.Email ?? string.Empty,
            IsActive = profile.User.IsActive,
            Role = profile.Role
        });
    }

    // [FromRoute]: sin él, "id" se rellenaría con el campo Id del formulario y la comprobación no serviría
    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] string id, EditUserViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var currentAdminId = User.GetRequiredUserId();
        var result = await userService.UpdateAsync(model, currentAdminId);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return View(model);
        }

        // si el administrador cambia su propia contraseña aquí, no debe perder la sesión
        if (model.Id == currentAdminId)
        {
            var user = await userManager.GetUserAsync(User);
            await signInManager.RefreshSignInAsync(user!);
        }

        TempData["Message"] = "Usuario actualizado correctamente.";
        return RedirectToAction("Details", new { id });
    }

    // página de confirmación
    [HttpGet]
    public async Task<IActionResult> Delete(string id)
    {
        var model = await userService.GetProfileAsync(id);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var result = await userService.DeleteAsync(id, User.GetRequiredUserId());
        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
            return RedirectToAction("Index");
        }

        TempData["Message"] = "Usuario eliminado correctamente.";
        return RedirectToAction("Index");
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
