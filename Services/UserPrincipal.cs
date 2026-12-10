using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AgendaLabs.Models;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AgendaLabs.Services;

public static class UserPrincipal
{
    public const string StampClaim = "agendalabs:stamp";

    public static ClaimsPrincipal Create(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(StampClaim, Stamp(user))
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    /// <summary>
    /// Muda sempre que nome, e-mail, papel ou senha mudam. O cookie é validado a cada requisição
    /// contra o banco: usuário removido/alterado é deslogado na hora.
    /// </summary>
    public static string Stamp(User user) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{user.Role}|{user.Name}|{user.Email}|{user.PasswordHash}")))[..32];

    public static int? GetUserId(this ClaimsPrincipal principal) =>
        int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static bool IsAdmin(this ClaimsPrincipal principal) => principal.IsInRole(Roles.Admin);
}
