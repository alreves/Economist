using Economist.Articles;
using Economist.Http;
using FixedExpenses.Api.Messaging;
using Economist.Organization;
using FixedExpenses.Api.Services;
using FixedExpenses.DataAccess;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEconomistObservability(
    builder.Configuration,
    "fixed-expenses-api");
var connectionString = builder.Configuration.GetConnectionString("FixedExpensesDb")
    ?? throw new InvalidOperationException("Connection string 'FixedExpensesDb' is not configured.");
builder.Services.AddDbContext<FixedExpensesDbContext>(options => options.UseNpgsql(connectionString));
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
builder.Services.AddScoped<
    IConditionallyFixedExpenseDocumentService,
    ConditionallyFixedExpenseDocumentService>();
builder.Services.AddScoped<
    IConditionallyFixedExpenseWorkspaceService,
    ConditionallyFixedExpenseWorkspaceService>();
builder.Services.AddFixedExpenseKafkaFlow(builder.Configuration);
if (builder.Configuration.GetValue("Kafka:Enabled", false))
{
    builder.Services.AddOutboxRelay<FixedExpensesDbContext>(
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
    var dbContext = scope.ServiceProvider.GetRequiredService<FixedExpensesDbContext>();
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
