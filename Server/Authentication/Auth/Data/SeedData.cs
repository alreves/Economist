using Auth.Models;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Auth.Data;

public static class SeedData
{
    public const string WebClientId = "economist-web";
    public const string ServiceClientId = "economist-service";

    public static async Task EnsureSeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var applications = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
        var scopes = scope.ServiceProvider.GetRequiredService<IOpenIddictScopeManager>();

        // Users
        if (!await db.Users.AnyAsync())
        {
            var demoPassword = configuration["Seed:DemoPassword"] ?? "Passw0rd!";
            db.Users.AddRange(
                new ApplicationUser
                {
                    UserName = "admin",
                    DisplayName = "Администратор",
                    PasswordHash = PasswordHasher.Hash(demoPassword)
                },
                new ApplicationUser
                {
                    UserName = "user",
                    DisplayName = "Демо-пользователь",
                    PasswordHash = PasswordHasher.Hash(demoPassword)
                });

            await db.SaveChangesAsync();
        }
        else
        {
            var users = await db.Users.ToListAsync();
            var changed = false;

            var admin = users.SingleOrDefault(x => x.UserName == "admin");
            if (admin?.DisplayName == "Administrator")
            {
                admin.DisplayName = "Администратор";
                changed = true;
            }

            var demoUser = users.SingleOrDefault(x => x.UserName == "user");
            if (demoUser?.DisplayName == "Demo User")
            {
                demoUser.DisplayName = "Демо-пользователь";
                changed = true;
            }

            if (changed)
            {
                await db.SaveChangesAsync();
            }
        }

        // Scopes
        await EnsureScopeAsync(scopes, Scopes.OpenId, "OpenID Connect", "OpenID Connect scope");
        await EnsureScopeAsync(scopes, Scopes.Profile, "Profile", "User profile");
        await EnsureScopeAsync(scopes, Scopes.Email, "Email", "User email");
        await EnsureScopeAsync(scopes, Scopes.Roles, "Roles", "User roles");
        await EnsureScopeAsync(scopes, Scopes.OfflineAccess, "Offline access", "Refresh token access");
        await EnsureScopeAsync(scopes, "api", "Economist API", "Access to the Economist API");

        // Client application
        var clientRedirectUris = configuration.GetSection("Auth:ClientRedirectUris").Get<string[]>()
            ?? ["http://localhost:8081/auth-callback.html", "http://localhost:5173/auth-callback.html"];

        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = WebClientId,
            ClientType = ClientTypes.Public,
            ConsentType = ConsentTypes.Implicit,
            DisplayName = "Economist Web UI",
            Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.Endpoints.EndSession,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.GrantTypes.RefreshToken,
                Permissions.ResponseTypes.Code,
                Permissions.Scopes.Email,
                Permissions.Scopes.Profile,
                Permissions.Scopes.Roles,
                Permissions.Prefixes.Scope + Scopes.OfflineAccess,
                Permissions.Prefixes.Scope + "api",
            },
            Requirements =
            {
                Requirements.Features.ProofKeyForCodeExchange
            }
        };

        foreach (var uri in clientRedirectUris)
        {
            descriptor.RedirectUris.Add(new Uri(uri));
            descriptor.PostLogoutRedirectUris.Add(new Uri(uri));
        }

        var existing = await applications.FindByClientIdAsync(WebClientId);
        if (existing is null)
        {
            await applications.CreateAsync(descriptor);
        }
        else
        {
            // Idempotent update: keep the descriptor in sync with configuration.
            await applications.UpdateAsync(existing, descriptor);
        }

        await EnsureServiceClientAsync(
            applications,
            configuration["Auth:ServiceClientSecret"] ?? "economist-service-secret");
    }

    private static async Task EnsureServiceClientAsync(
        IOpenIddictApplicationManager manager,
        string clientSecret)
    {
        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = ServiceClientId,
            ClientType = ClientTypes.Confidential,
            ClientSecret = clientSecret,
            ConsentType = ConsentTypes.Systematic,
            DisplayName = "Economist background services",
            Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.GrantTypes.ClientCredentials,
                Permissions.Prefixes.Scope + "api"
            }
        };
        var existing = await manager.FindByClientIdAsync(ServiceClientId);
        if (existing is null)
        {
            await manager.CreateAsync(descriptor);
        }
        else
        {
            await manager.UpdateAsync(existing, descriptor);
        }
    }

    private static async Task EnsureScopeAsync(IOpenIddictScopeManager manager, string name, string displayName, string description)
    {
        if (await manager.FindByNameAsync(name) is not null)
        {
            return;
        }

        await manager.CreateAsync(new OpenIddictScopeDescriptor
        {
            Name = name,
            DisplayName = displayName,
            Description = description,
            Resources = { "economist-api" }
        });
    }
}

