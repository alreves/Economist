using System.Security.Claims;

namespace ServiceCostCalculations.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string GetAuditUserName(this ClaimsPrincipal principal)
    {
        var userName = principal.FindFirst("display_name")?.Value
            ?? principal.FindFirst("preferred_username")?.Value
            ?? principal.FindFirst("name")?.Value
            ?? principal.FindFirst("sub")?.Value;

        return string.IsNullOrWhiteSpace(userName) ? "Неизвестный пользователь" : userName;
    }
}
