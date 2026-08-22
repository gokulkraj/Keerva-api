using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.Text;
using KeervaBotonics.API.Data;
using KeervaBotonics.API.Services;
using KeervaBotonics.API.Services.Interfaces;
using KeervaBotonics.API.Helpers;
using KeervaBotonics.API.Middleware;
using FluentValidation;
using FluentValidation.AspNetCore;
using Resend;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Serilog.Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .WriteTo.File("logs/keerva-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();

// Add DbContext
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString, b => b.MigrationsAssembly("KeervaBotonics.API")));

// Add Application Services
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IContactService, ContactService>();
builder.Services.AddScoped<JwtHelper>();
builder.Services.AddScoped<ICustomerService, CustomerService>();

// Add Notification Services
var resendApiToken = builder.Configuration["Resend:ApiToken"];
if (string.IsNullOrWhiteSpace(resendApiToken))
    throw new InvalidOperationException("Resend:ApiToken is not configured. Set it via appsettings.{Environment}.json, an environment variable, or user-secrets — never commit a real API key to appsettings.json.");
builder.Services.AddResend(o => o.ApiToken = resendApiToken);
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IWhatsAppService, WhatsAppBusinessPlatformService>();
builder.Services.AddHttpClient<IWhatsAppService, WhatsAppBusinessPlatformService>();

// Add Payment Services
builder.Services.AddScoped<IPaymentService, RazorpayPaymentService>();
builder.Services.AddHttpClient<IPaymentService, RazorpayPaymentService>();

// Add Validation
builder.Services.AddValidatorsFromAssemblyContaining(typeof(Program));
builder.Services.AddFluentValidationAutoValidation();

// Add JWT Authentication
var jwtSecret = builder.Configuration["Jwt:Secret"];
if (string.IsNullOrWhiteSpace(jwtSecret))
    throw new InvalidOperationException("JWT Secret is not configured. Set Jwt:Secret via appsettings.{Environment}.json, an environment variable, or user-secrets — never commit a real secret to appsettings.json.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "KeervaBotonics";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "KeervaBotonicsApp";

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

builder.Services.AddAuthorization();

// Add CORS. Local dev origins are always allowed; production origins (the deployed
// frontend's real domain) are added via the "Cors:AllowedOrigins" config section
// (appsettings.Production.json or an environment variable) without a code change.
var devOrigins = new[]
{
    "http://localhost:4200", "https://localhost:4200",
    "http://localhost:3000", "https://localhost:3000",
    "http://localhost:4300", "https://localhost:4300"
};
var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
var allowedOrigins = devOrigins.Concat(configuredOrigins).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

var app = builder.Build();

// Apply migrations and seed data
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();
    SeedData.Seed(dbContext, app.Configuration, app.Logger);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();

app.UseCors("AllowFrontend");

app.UseHttpsRedirection();
app.UseStaticFiles(); // Enable serving static files from wwwroot
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

public partial class Program { }
