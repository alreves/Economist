using Economist.Data;
using Economist.Data.Organization;
using Economist.Data.Register;
using Economist.Data.FixedExpenses;
using Economist.Data.Articles;
using Economist.Data.UserSettings;
using Economist.DataAccess;
using Api.Organization;
using Api.FixedExpenses;
using Api.Articles;
using Api.UserSettings;
using Api.Messaging;
using Api.Register;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddEconomistData(builder.Configuration);
builder.Services.AddRegisterDocumentKafkaFlow(builder.Configuration);
if (builder.Configuration.GetValue("Kafka:Enabled", false))
{
    builder.Services.AddHostedService<OutboxRelay>();
}

builder.Services.AddHostedService<LegacyRegisterOutboxBackfillHostedService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<ForwardAuthorizationHandler>();
var organizationServiceBaseUrl =
    (builder.Configuration["OrganizationService:BaseUrl"] ?? "http://localhost:5035").TrimEnd('/') + "/";
builder.Services
    .AddHttpClient<IOrganizationDirectoryClient, HttpOrganizationDirectoryClient>(client =>
    {
        client.BaseAddress = new Uri(organizationServiceBaseUrl);
    })
    .AddHttpMessageHandler<ForwardAuthorizationHandler>();
var registerServiceBaseUrl =
    (builder.Configuration["RegisterService:BaseUrl"] ?? "http://localhost:5036").TrimEnd('/') + "/";
builder.Services
    .AddHttpClient<IIncomeExpensesRegisterClient, HttpIncomeExpensesRegisterClient>(client =>
    {
        client.BaseAddress = new Uri(registerServiceBaseUrl);
    })
    .AddHttpMessageHandler<ForwardAuthorizationHandler>();
var fixedExpensesServiceBaseUrl =
    (builder.Configuration["FixedExpensesService:BaseUrl"] ?? "http://localhost:5037").TrimEnd('/') + "/";
builder.Services
    .AddHttpClient<
        IConditionallyFixedExpenseDocumentClient,
        HttpConditionallyFixedExpenseDocumentClient>(client =>
    {
        client.BaseAddress = new Uri(fixedExpensesServiceBaseUrl);
    })
    .AddHttpMessageHandler<ForwardAuthorizationHandler>();
var articlesServiceBaseUrl =
    (builder.Configuration["ArticlesService:BaseUrl"] ?? "http://localhost:5038").TrimEnd('/') + "/";
builder.Services
    .AddHttpClient<IIncomeExpensesItemClient, HttpIncomeExpensesItemClient>(client =>
    {
        client.BaseAddress = new Uri(articlesServiceBaseUrl);
    })
    .AddHttpMessageHandler<ForwardAuthorizationHandler>();
var userSettingsServiceBaseUrl =
    (builder.Configuration["UserSettingsService:BaseUrl"] ?? "http://localhost:5039").TrimEnd('/') + "/";
builder.Services
    .AddHttpClient<IUserSettingClient, HttpUserSettingClient>(client =>
    {
        client.BaseAddress = new Uri(userSettingsServiceBaseUrl);
    })
    .AddHttpMessageHandler<ForwardAuthorizationHandler>();

// JWT bearer authentication against the separate Auth server (OpenIddict).
var authAuthority = builder.Configuration["Auth:Authority"] ?? "http://localhost:5034";
var authAudience = builder.Configuration["Auth:Audience"] ?? "economist-api";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = authAuthority;
        options.Audience = authAudience;
        options.RequireHttpsMetadata = false;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = builder.Configuration.GetValue("Auth:ValidateIssuer", true),
            ValidIssuer = builder.Configuration["Auth:Issuer"] ?? authAuthority,
            ValidateAudience = true,
            ValidAudience = authAudience,
            ValidateLifetime = true,
        };
    });

builder.Services.AddAuthorization(options =>
{
    // Everything except /health requires an authenticated user by default.
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// Apply pending migrations on startup.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<EconomistDbContext>();
    if (dbContext.Database.IsRelational())
    {
        await dbContext.Database.MigrateAsync();
    }
    else
    {
        await dbContext.Database.EnsureCreatedAsync();
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.MapControllers();

app.Run();

public partial class Program;

