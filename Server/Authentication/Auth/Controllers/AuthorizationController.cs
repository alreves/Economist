using System.Security.Claims;
using Auth.Data;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Auth.Controllers;

public class AuthorizationController : Controller
{
    private readonly AuthDbContext _db;
    private readonly IOpenIddictScopeManager _scopeManager;

    public AuthorizationController(AuthDbContext db, IOpenIddictScopeManager scopeManager)
    {
        _db = db;
        _scopeManager = scopeManager;
    }

    // GET/POST /connect/authorize
    [HttpGet("~/connect/authorize")]
    [HttpPost("~/connect/authorize")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Authorize()
    {
        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");

        // Retrieve the user principal stored in the authentication cookie.
        var result = await HttpContext.AuthenticateAsync(AuthConstants.CookieScheme);

        if (!result.Succeeded)
        {
            // If the user is not authenticated, redirect to the login page.
            return Challenge(
                new AuthenticationProperties
                {
                    RedirectUri = Request.PathBase + Request.Path + Request.QueryString
                },
                AuthConstants.CookieScheme);
        }

        return await IssueAuthorizationAsync(request, result.Principal!);
    }

    private async Task<IActionResult> IssueAuthorizationAsync(OpenIddictRequest request, ClaimsPrincipal user)
    {
        var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        var dbUser = userId is null
            ? null
            : await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id.ToString() == userId);

        if (dbUser is null)
        {
            // The cookie references a user that no longer exists — force re-login.
            await HttpContext.SignOutAsync(AuthConstants.CookieScheme);
            return Challenge(new AuthenticationProperties(), AuthConstants.CookieScheme);
        }

        var identity = new ClaimsIdentity(
            authenticationType: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            nameType: Claims.Name,
            roleType: Claims.Role);

        identity.AddClaim(Claims.Subject, userId!);
        identity.AddClaim(Claims.Name, dbUser.UserName);
        identity.AddClaim(Claims.PreferredUsername, dbUser.UserName);

        if (!string.IsNullOrEmpty(dbUser.DisplayName))
        {
            identity.AddClaim("display_name", dbUser.DisplayName);
        }

        identity.SetScopes(request.GetScopes());
        identity.SetResources(await _scopeManager.ListResourcesAsync(identity.GetScopes()).ToListAsync());

        identity.SetDestinations(GetDestinations);

        return SignIn(new ClaimsPrincipal(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private static IEnumerable<string> GetDestinations(Claim claim)
    {
        switch (claim.Type)
        {
            case Claims.Name:
            case Claims.PreferredUsername:
            case "display_name":
                yield return Destinations.AccessToken;
                if (claim.Subject!.HasScope(Scopes.Profile))
                {
                    yield return Destinations.IdentityToken;
                }
                yield break;

            default:
                yield return Destinations.AccessToken;
                yield break;
        }
    }

    // GET/POST /connect/token
    [HttpPost("~/connect/token")]
    [IgnoreAntiforgeryToken]
    [Produces("application/json")]
    public async Task<IActionResult> Exchange()
    {
        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");

        if (request.IsClientCredentialsGrantType())
        {
            var clientId = request.ClientId
                ?? throw new InvalidOperationException("The client identifier is missing.");
            var identity = new ClaimsIdentity(
                authenticationType: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                nameType: Claims.Name,
                roleType: Claims.Role);
            identity.AddClaim(Claims.Subject, clientId);
            identity.AddClaim(Claims.Name, clientId);
            identity.SetScopes(request.GetScopes());
            identity.SetResources(await _scopeManager
                .ListResourcesAsync(identity.GetScopes())
                .ToListAsync());
            identity.SetDestinations(_ => [Destinations.AccessToken]);
            return SignIn(
                new ClaimsPrincipal(identity),
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        if (request.IsAuthorizationCodeGrantType() || request.IsRefreshTokenGrantType())
        {
            var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            var principal = result.Principal;

            if (principal is null)
            {
                return Forbid(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            }

            var userId = principal.GetClaim(Claims.Subject);
            var user = userId is null
                ? null
                : await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id.ToString() == userId);

            if (user is null)
            {
                return Forbid(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            }

            var identity = new ClaimsIdentity(
                authenticationType: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                nameType: Claims.Name,
                roleType: Claims.Role);

            identity.AddClaim(Claims.Subject, userId!);
            identity.AddClaim(Claims.Name, user.UserName);
            identity.AddClaim(Claims.PreferredUsername, user.UserName);
            if (!string.IsNullOrEmpty(user.DisplayName))
            {
                identity.AddClaim("display_name", user.DisplayName);
            }

            identity.SetScopes(principal.GetScopes());
            identity.SetResources(await _scopeManager.ListResourcesAsync(identity.GetScopes()).ToListAsync());
            identity.SetDestinations(GetDestinations);

            return SignIn(new ClaimsPrincipal(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        return BadRequest(new { error = "unsupported_grant_type" });
    }

    [HttpGet("~/connect/userinfo")]
    [HttpPost("~/connect/userinfo")]
    public async Task<IActionResult> UserInfo()
    {
        var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

        if (result.Principal is not { } principal)
        {
            return Challenge(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        var userId = principal.GetClaim(Claims.Subject);
        var user = userId is null
            ? null
            : await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id.ToString() == userId);

        if (user is null)
        {
            return Forbid(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        var claims = new Dictionary<string, object>
        {
            [Claims.Subject] = userId!,
            [Claims.PreferredUsername] = user.UserName,
        };

        if (!string.IsNullOrEmpty(user.DisplayName))
        {
            claims[Claims.Name] = user.DisplayName;
        }

        return Ok(claims);
    }

    [HttpGet("~/connect/endsession")]
    [HttpPost("~/connect/endsession")]
    public async Task<IActionResult> EndSession()
    {
        var request = HttpContext.GetOpenIddictServerRequest();

        var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (result.Succeeded)
        {
            await HttpContext.SignOutAsync(AuthConstants.CookieScheme);
        }

        if (request is not null && !string.IsNullOrEmpty(request.PostLogoutRedirectUri))
        {
            return SignOut(
                new AuthenticationProperties
                {
                    RedirectUri = request.PostLogoutRedirectUri
                },
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        return SignOut(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
}
