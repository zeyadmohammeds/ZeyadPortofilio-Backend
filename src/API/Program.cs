using System.Text;
using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.IdentityModel.Tokens;
using ModelContextProtocol.Server;
using ModelContextProtocol.AspNetCore;
using Portfolio.API.Mcp;
using Portfolio.API.Middleware;
using Portfolio.API.Services;
using Portfolio.Application;
using Portfolio.Application.Common;
using Portfolio.Application.Interfaces;
using Portfolio.Infrastructure;
using Portfolio.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Serilog;

// Resolve the content root robustly across hosts:
// - `dotnet run` local: CWD is the project folder (has appsettings.json)
// - IIS / ANCM in-process: CWD is System32\inetsrv (never has it) — the app files,
//   including the server-side appsettings.json, live in AppContext.BaseDirectory.
// Forcing CWD unconditionally made production look for config in System32 and
// crash at startup (HTTP 500.30).
var contentRoot = Directory.GetCurrentDirectory();
if (!File.Exists(Path.Combine(contentRoot, "appsettings.json"))
    && File.Exists(Path.Combine(AppContext.BaseDirectory, "appsettings.json")))
{
    contentRoot = AppContext.BaseDirectory;
}

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = contentRoot
});

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Persist DataProtection keys inside the app folder: shared-hosting app-pool
// identities often have no writable user profile, which otherwise crashes
// startup under IIS (HTTP 500.30).
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(contentRoot, "DataProtection-Keys")))
    .SetApplicationName("ZeyadPortfolio");
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<PortfolioMcpServer>();

builder.Services.AddScoped<PortfolioMcpServer>();

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
});
builder.Services.AddVersionedApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    // appsettings ships an empty key on purpose (no secrets in git).
    // Dev fallback only — set the Jwt__Key environment variable in production.
    jwtKey = "dev-jwt-key-change-me-in-production-0123456789";
    Log.Warning("Jwt:Key is not configured; using the development fallback key. Set Jwt__Key in production.");
}
var jwtIssuer = string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Issuer"]) ? "PortfolioApi" : builder.Configuration["Jwt:Issuer"];
var jwtAudience = string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Audience"]) ? "PortfolioFrontend" : builder.Configuration["Jwt:Audience"];

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});

builder.Services.AddMemoryCache();
builder.Services.AddInMemoryRateLimiting();
builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();
builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimiting"));

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(
                "http://localhost:3000",
                "http://localhost:5173",
                "http://localhost:8080",
                "http://localhost:8081",
                "https://zeyadportfolio.runasp.net",
                "https://zeyadmohammeds.pages.dev",
                // Vercel production & preview deployments
                "https://zeyadportofilio.vercel.app",
                "https://simple-portofilio.vercel.app",
                "https://zeyad-portofilio.vercel.app",
                "https://zeyad-portofolio-frontend.vercel.app",
                "https://zeyad-portofilio-frontend.vercel.app",
                "https://zeyadportofilio-frontend.vercel.app",
                "https://zeyadmohammeds-portfolio.vercel.app")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<RequestResponseLoggingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();
app.UseHttpsRedirection();
app.UseIpRateLimiting();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();
// Explicit pattern: parameterless MapMcp() only mapped the legacy SSE endpoints
// (/sse, /message) — Streamable HTTP clients (ChatGPT, Gemini) POST to /mcp.
app.MapMcp("/mcp");

await DbSeeder.SeedAsync(app.Services);

app.Run();
