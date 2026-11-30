using System.Security.Claims;
using hoteles.Models;

namespace hoteles.Utilities;

public static class ClaimsPrincipalExtensions
{
    // id del usuario que ha iniciado sesión (usar solo en acciones con [Authorize])
    public static string GetRequiredUserId(this ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("La sesión no contiene el identificador del usuario.");
    }

    // false también para los visitantes sin sesión
    public static bool IsAuthorOf(this ClaimsPrincipal user, Review review)
    {
        return user.FindFirstValue(ClaimTypes.NameIdentifier) == review.UserId;
    }
}
