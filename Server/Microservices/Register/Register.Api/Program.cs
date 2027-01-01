using Economist.Http;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Register.Api.Messaging;
using Economist.Organization;
using Register.Api.Services;
using Register.DataAccess;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEconomistObservability(
    builder.Configuration,
    "register-api");
var connectionString = builder.Configuration.GetConnectionString("RegisterDb")
    ?? throw new InvalidOperationException("Connection string 'RegisterDb' is not configured.");
builder.Services.AddDbContext<RegisterDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<RegisterQueryService>();
builder.Services.AddScoped<RegisterWorkspaceService>();
builder.Services.AddScoped<RegisterProjectionApplier>();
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
builder.Services.AddRegisterConsumerKafkaFlow(builder.Configuration);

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
    var dbContext = scope.ServiceProvider.GetRequiredService<RegisterDbContext>();
    if (dbContext.Database.IsRelational())
    {
        await dbContext.Database.MigrateAsync();
    }
    else
    {
        await dbContext.Database.EnsureCreatedAsync();
    }
}

if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseEconomistObservability();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapControllers();
app.Run();

public partial class Program;
