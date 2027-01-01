using ExpenseDistributionRegister.Api.Messaging;
using ExpenseDistributionRegister.Api.Services;
using ExpenseDistributionRegister.DataAccess;
using Economist.Http;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEconomistObservability(
    builder.Configuration,
    "expense-distribution-register-api");
var connectionString = builder.Configuration.GetConnectionString(
        "ExpenseDistributionRegisterDb")
    ?? throw new InvalidOperationException(
        "Connection string 'ExpenseDistributionRegisterDb' is not configured.");
builder.Services.AddDbContext<ExpenseDistributionRegisterDbContext>(
    options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<ExpenseDistributionRegisterProjectionApplier>();
builder.Services.AddScoped<ExpenseDistributionRegisterWorkspaceService>();
builder.Services.AddScoped<ExpenseDistributionRegisterLevelBackfillService>();
builder.Services.AddExpenseDistributionRegisterKafkaFlow(builder.Configuration);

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
    var dbContext = scope.ServiceProvider
        .GetRequiredService<ExpenseDistributionRegisterDbContext>();
    if (dbContext.Database.IsRelational())
    {
        await dbContext.Database.MigrateAsync();
    }
    else
    {
        await dbContext.Database.EnsureCreatedAsync();
    }

    await scope.ServiceProvider
        .GetRequiredService<ExpenseDistributionRegisterLevelBackfillService>()
        .BackfillAsync();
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
