using Economist.Http;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ServiceCostCalculations.Api.Clients;
using ServiceCostCalculations.Api.Messaging;
using ServiceCostCalculations.Api.Services;
using ServiceCostCalculations.DataAccess;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEconomistObservability(
    builder.Configuration,
    "service-cost-calculations-api");
var connectionString = builder.Configuration.GetConnectionString("ServiceCostCalculationsDb")
    ?? throw new InvalidOperationException(
        "Connection string 'ServiceCostCalculationsDb' is not configured.");
builder.Services.AddDbContext<ServiceCostCalculationsDbContext>(
    options => options.UseNpgsql(connectionString));
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<ForwardAuthorizationHandler>();
var authAuthority = builder.Configuration["Auth:Authority"] ?? "http://localhost:5034";
builder.Services.AddSingleton(provider => new ServiceTokenProvider(
    new HttpClient
    {
        BaseAddress = new Uri(authAuthority.TrimEnd('/') + "/")
    },
    builder.Configuration));
builder.Services.AddTransient<ServiceAccessTokenHandler>();
var actualServiceQuantitiesBaseUrl =
    (builder.Configuration["ActualServiceQuantitiesService:BaseUrl"]
        ?? "http://localhost:5042").TrimEnd('/') + "/";
builder.Services
    .AddHttpClient<IActualServiceQuantityClient, HttpActualServiceQuantityClient>(client =>
    {
        client.BaseAddress = new Uri(actualServiceQuantitiesBaseUrl);
    })
    .AddHttpMessageHandler<ServiceAccessTokenHandler>();
var serviceProvisionBaseUrl =
    (builder.Configuration["ServiceProvisionService:BaseUrl"]
        ?? "http://localhost:5040").TrimEnd('/') + "/";
builder.Services
    .AddHttpClient<IServiceProvisionClient, HttpServiceProvisionClient>(client =>
    {
        client.BaseAddress = new Uri(serviceProvisionBaseUrl);
    })
    .AddHttpMessageHandler<ServiceAccessTokenHandler>();
var expenseDistributionRegisterBaseUrl =
    (builder.Configuration["ExpenseDistributionRegisterService:BaseUrl"]
        ?? "http://localhost:5045").TrimEnd('/') + "/";
builder.Services
    .AddHttpClient<
        IExpenseDistributionRegisterClient,
        HttpExpenseDistributionRegisterClient>(client =>
    {
        client.BaseAddress = new Uri(expenseDistributionRegisterBaseUrl);
    })
    .AddHttpMessageHandler<ServiceAccessTokenHandler>();
var registerBaseUrl =
    (builder.Configuration["RegisterService:BaseUrl"]
        ?? "http://localhost:5036").TrimEnd('/') + "/";
builder.Services
    .AddHttpClient<IRegisterLedgerClient, HttpRegisterLedgerClient>(client =>
    {
        client.BaseAddress = new Uri(registerBaseUrl);
    })
    .AddHttpMessageHandler<ServiceAccessTokenHandler>();
builder.Services.AddScoped<IDocumentIdService, DocumentIdService>();
builder.Services.AddScoped<IDocumentNumberService, DocumentNumberService>();
builder.Services.AddScoped<
    IServiceCostCalculationDocumentService,
    ServiceCostCalculationDocumentService>();
builder.Services.AddScoped<
    IServiceCostCalculationWorkspaceService,
    ServiceCostCalculationWorkspaceService>();
builder.Services.AddScoped<
    IServiceCostCalculationProcessor,
    ServiceCostCalculationProcessor>();
builder.Services.AddScoped<
    IServiceCostCalculationHierarchyBuilder,
    ServiceCostCalculationHierarchyBuilder>();
builder.Services.AddScoped<ServiceCostCalculationHierarchyService>();
builder.Services.AddScoped<
    IServiceCostCalculationCancellationProcessor,
    ServiceCostCalculationCancellationProcessor>();
builder.Services.AddScoped<
    IServiceCostCalculationCalculator,
    ServiceCostCalculationCalculator>();
builder.Services.AddServiceCostCalculationsKafkaFlow(builder.Configuration);
if (builder.Configuration.GetValue("Kafka:Enabled", false))
{
    builder.Services.AddOutboxRelay<ServiceCostCalculationsDbContext>(
        KafkaFlowRegistration.CommandProducerName);
    builder.Services.AddHostedService<ServiceCostCalculationHierarchyBackfillService>();
}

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
    var dbContext = scope.ServiceProvider.GetRequiredService<ServiceCostCalculationsDbContext>();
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
