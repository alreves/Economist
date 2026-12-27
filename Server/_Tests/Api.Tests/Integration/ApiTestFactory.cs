using System.Security.Claims;
using System.Text.Encodings.Web;
using Economist.Data.Organization;
using Economist.Data.Register;
using Economist.Data.FixedExpenses;
using Economist.Data.Articles;
using Economist.Data.UserSettings;
using Economist.DataAccess;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Api.Tests.Integration;

public class ApiTestFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            var descriptorsToRemove = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<EconomistDbContext>) ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    (d.ServiceType.IsGenericType &&
                     d.ServiceType.GetGenericTypeDefinition().Name.StartsWith("IDbContextOptionsConfiguration")))
                .ToList();

            foreach (var descriptor in descriptorsToRemove)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<EconomistDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            services.RemoveAll<IOrganizationDirectoryClient>();
            services.AddScoped<IOrganizationDirectoryClient, LocalOrganizationDirectoryClient>();
            services.RemoveAll<IIncomeExpensesRegisterClient>();
            services.AddScoped<IIncomeExpensesRegisterClient, OutboxRegisterProjectionClient>();
            services.RemoveAll<IConditionallyFixedExpenseDocumentClient>();
            services.AddScoped<
                IConditionallyFixedExpenseDocumentClient,
                LocalConditionallyFixedExpenseDocumentClient>();
            services.RemoveAll<IIncomeExpensesItemClient>();
            services.AddScoped<IIncomeExpensesItemClient, LocalIncomeExpensesItemClient>();
            services.RemoveAll<IUserSettingClient>();
            services.AddScoped<IUserSettingClient, LocalUserSettingClient>();

            // Replace JWT bearer with an always-authenticated test scheme so the
            // integration tests can exercise protected endpoints without a live Auth server.
            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                options.DefaultScheme = TestAuthHandler.SchemeName;
            });
        });
    }

    private sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "Test";

        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new[]
            {
                new Claim("sub", "1"),
                new Claim("name", "test-user"),
                new Claim("preferred_username", "test-user"),
            };
            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
