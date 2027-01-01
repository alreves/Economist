using Microsoft.AspNetCore.Authentication.JwtBearer;
using Economist.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Organization.Api.Services;
using Organization.DataAccess;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEconomistObservability(
    builder.Configuration,
    "organization-api");

var connectionString = builder.Configuration.GetConnectionString("OrganizationDb")
    ?? throw new InvalidOperationException("Connection string 'OrganizationDb' is not configured.");
builder.Services.AddDbContext<OrganizationDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379";
    options.InstanceName = "economist:";
});
builder.Services.AddScoped<IOrganizationCacheService, OrganizationCacheService>();
builder.Services.AddScoped<SubdivisionService>();
builder.Services.AddScoped<ISubdivisionService, CachedSubdivisionService>();
builder.Services.AddScoped<SubdivisionCharacteristicService>();
builder.Services.AddScoped<ISubdivisionCharacteristicService, CachedSubdivisionCharacteristicService>();
builder.Services.AddScoped<SubdivisionCharacteristicDocumentService>();
builder.Services.AddScoped<ISubdivisionCharacteristicDocumentService, CachedSubdivisionCharacteristicDocumentService>();
builder.Services.AddScoped<SubdivisionCharacteristicRegisterService>();
builder.Services.AddScoped<ISubdivisionCharacteristicRegisterService, CachedSubdivisionCharacteristicRegisterService>();
builder.Services.AddScoped<IDocumentIdService, DocumentIdService>();
builder.Services.AddScoped<IDocumentNumberService, DocumentNumberService>();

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
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<OrganizationDbContext>();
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
