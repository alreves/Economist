using System.Security.Claims;

namespace Economist.Http;

public static class ClaimsPrincipalExtensions
{
    public static string GetUserId(this ClaimsPrincipal principal)
    {
        var userId = principal.FindFirst("sub")?.Value
            ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new InvalidOperationException(
                "Authenticated user identifier is missing.");
        }

        return userId;
    }

    public static string GetAuditUserName(this ClaimsPrincipal principal)
    {
        var userName = principal.FindFirst("display_name")?.Value
            ?? principal.FindFirst("preferred_username")?.Value
            ?? principal.FindFirst("name")?.Value
            ?? principal.FindFirst("sub")?.Value;
        return string.IsNullOrWhiteSpace(userName)
            ? "Неизвестный пользователь"
            : userName;
    }
}
