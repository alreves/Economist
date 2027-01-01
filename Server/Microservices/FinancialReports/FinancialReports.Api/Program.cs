using Economist.Http;
using FinancialReports.Api.Clients;
using FinancialReports.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEconomistObservability(
    builder.Configuration,
    "financial-reports-api");
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<ForwardAuthorizationHandler>();

AddServiceClient<IRegisterReportClient, HttpRegisterReportClient>(
    builder,
    "RegisterService:BaseUrl",
    "http://localhost:5036");
AddServiceClient<IOrganizationReportClient, HttpOrganizationReportClient>(
    builder,
    "OrganizationService:BaseUrl",
    "http://localhost:5035");
AddServiceClient<IActualServiceReportClient, HttpActualServiceReportClient>(
    builder,
    "ActualServiceQuantitiesService:BaseUrl",
    "http://localhost:5042");
AddServiceClient<IServiceProvisionReportClient, HttpServiceProvisionReportClient>(
    builder,
    "ServiceProvisionService:BaseUrl",
    "http://localhost:5040");
AddServiceClient<
    IExpenseDistributionReportClient,
    HttpExpenseDistributionReportClient>(
    builder,
    "ExpenseDistributionRegisterService:BaseUrl",
    "http://localhost:5045");
builder.Services.AddScoped<FinancialReportService>();
builder.Services.AddSingleton<FinancialReportBuilder>();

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

static void AddServiceClient<TClient, TImplementation>(
    WebApplicationBuilder builder,
    string configurationKey,
    string defaultBaseUrl)
    where TClient : class
    where TImplementation : class, TClient
{
    var baseUrl = (builder.Configuration[configurationKey] ?? defaultBaseUrl)
        .TrimEnd('/') + "/";
    builder.Services
        .AddHttpClient<TClient, TImplementation>(client =>
        {
            client.BaseAddress = new Uri(baseUrl);
        })
        .AddHttpMessageHandler<ForwardAuthorizationHandler>();
}

public partial class Program;
