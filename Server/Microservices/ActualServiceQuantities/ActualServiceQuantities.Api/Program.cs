using ActualServiceQuantities.Api.Messaging;
using Economist.Organization;
using ActualServiceQuantities.Api.Register;
using ActualServiceQuantities.Api.Services;
using ActualServiceQuantities.DataAccess;
using Economist.Outbox;
using Economist.Http;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEconomistObservability(
    builder.Configuration,
    "actual-service-quantities-api");
var connectionString = builder.Configuration.GetConnectionString("ActualServiceQuantitiesDb")
    ?? throw new InvalidOperationException(
        "Connection string 'ActualServiceQuantitiesDb' is not configured.");
builder.Services.AddDbContext<ActualServiceQuantitiesDbContext>(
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
builder.Services.AddScoped<IDocumentIdService, DocumentIdService>();
builder.Services.AddScoped<IDocumentNumberService, DocumentNumberService>();
builder.Services.AddScoped<IProvidedServiceService, ProvidedServiceService>();
builder.Services.AddScoped<
    IActualServiceQuantityDocumentService,
    ActualServiceQuantityDocumentService>();
builder.Services.AddScoped<
    IActualServiceQuantityWorkspaceService,
    ActualServiceQuantityWorkspaceService>();
builder.Services.AddScoped<ActualServiceQuantityRegisterBackfillService>();
builder.Services.AddActualServiceQuantitiesKafkaFlow(builder.Configuration);
if (builder.Configuration.GetValue("Kafka:Enabled", false))
{
    builder.Services.AddOutboxRelay<ActualServiceQuantitiesDbContext>(
        KafkaFlowRegistration.ProducerName);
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
    var dbContext = scope.ServiceProvider.GetRequiredService<ActualServiceQuantitiesDbContext>();
    if (dbContext.Database.IsRelational())
    {
        await dbContext.Database.MigrateAsync();
    }
    else
    {
        await dbContext.Database.EnsureCreatedAsync();
    }

    var backfill = scope.ServiceProvider
        .GetRequiredService<ActualServiceQuantityRegisterBackfillService>();
    await backfill.BackfillAsync();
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
