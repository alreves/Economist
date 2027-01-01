using Economist.Articles;
using Economist.Http;
using Economist.Organization;
using IncomeExpenses.Api.Messaging;
using IncomeExpenses.Api.Services;
using IncomeExpenses.DataAccess;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEconomistObservability(
    builder.Configuration,
    "income-expenses-api");
var connectionString = builder.Configuration.GetConnectionString("IncomeExpensesDb")
    ?? throw new InvalidOperationException("Connection string 'IncomeExpensesDb' is not configured.");
builder.Services.AddDbContext<IncomeExpensesDbContext>(
    options => options.UseNpgsql(connectionString));
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<ForwardAuthorizationHandler>();
var organizationBaseUrl =
    (builder.Configuration["OrganizationService:BaseUrl"] ?? "http://localhost:5035").TrimEnd('/') + "/";
builder.Services
    .AddHttpClient<IOrganizationDirectoryClient, HttpOrganizationDirectoryClient>(client =>
    {
        client.BaseAddress = new Uri(organizationBaseUrl);
    })
    .AddHttpMessageHandler<ForwardAuthorizationHandler>();
var articlesBaseUrl =
    (builder.Configuration["ArticlesService:BaseUrl"] ?? "http://localhost:5038").TrimEnd('/') + "/";
builder.Services
    .AddHttpClient<IArticlesDirectoryClient, HttpArticlesDirectoryClient>(client =>
    {
        client.BaseAddress = new Uri(articlesBaseUrl);
    })
    .AddHttpMessageHandler<ForwardAuthorizationHandler>();
builder.Services.AddScoped<IDocumentIdService, DocumentIdService>();
builder.Services.AddScoped<IDocumentNumberService, DocumentNumberService>();
builder.Services.AddScoped<IIncomeExpensesInputService, IncomeExpensesInputService>();
builder.Services.AddScoped<IIncomeExpensesWorkspaceService, IncomeExpensesWorkspaceService>();
builder.Services.AddIncomeExpensesKafkaFlow(builder.Configuration);
if (builder.Configuration.GetValue("Kafka:Enabled", false))
{
    builder.Services.AddOutboxRelay<IncomeExpensesDbContext>(
        KafkaFlowRegistration.DocumentProducerName);
}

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
            ValidateLifetime = true
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<IncomeExpensesDbContext>();
    if (dbContext.Database.IsRelational())
    {
        await dbContext.Database.MigrateAsync();
    }
    else
    {
        await dbContext.Database.EnsureCreatedAsync();
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseEconomistObservability();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapControllers();
app.Run();

public partial class Program;
