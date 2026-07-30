using DotNetEnv;
using EMS.Api.Middleware;
using EMS.Api.Seed;
using EMS.Repository.Context;
using EMS.Repository.Entities;
using EMS.Repository.Implementations;
using EMS.Repository.Interfaces;
using EMS.Service.Configurations;
using EMS.Service.Interfaces;
using EMS.Service.Services;
using EMS.Service.Validators;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

Env.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["ConnectionStrings:DefaultConnection"] = Environment.GetEnvironmentVariable("DB_CONNECTION"),
    ["Jwt:Key"] = Environment.GetEnvironmentVariable("JWT_KEY"),
    ["EmailSettings:Username"] = Environment.GetEnvironmentVariable("EMAIL_USERNAME"),
    ["EmailSettings:Password"] = Environment.GetEnvironmentVariable("EMAIL_PASSWORD"),
    ["EmailSettings:SenderEmail"] = Environment.GetEnvironmentVariable("EMAIL_SENDER")
});


#region Controller & API Configuration

// Registers MVC controllers.
//
// Also customizes how validation errors are returned.
// This creates a cleaner and consistent response format for clients.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    })
    .ConfigureApiBehaviorOptions(options =>
    {

        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .SelectMany(kvp => kvp.Value!.Errors.Select(err =>
                {
                    // Convert property names to camelCase so they match JSON naming.
                    var field = char.ToLower(kvp.Key[0]) + kvp.Key[1..];

                    // Replace ASP.NET's default DateOnly parsing error
                    // with a user-friendly message.
                    var message = err.ErrorMessage.Contains("DateOnly") || err.ErrorMessage.Contains("date")
                        ? "Enter a valid date format (yyyy-MM-dd)."
                        : err.ErrorMessage;

                    return new { field, message };
                }))
                .ToList();

            var response = new
            {
                success = false,
                message = "Validation failed.",
                errors
            };

            return new BadRequestObjectResult(response);
        };
    });

#endregion

#region Swagger / API Documentation

// Enables API endpoint discovery for Swagger.
builder.Services.AddEndpointsApiExplorer();

// Registers Swagger so API documentation is generated automatically.
builder.Services.AddSwaggerGen();

#endregion

#region Application Configuration

// Loads JWT settings from appsettings.json.
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("Jwt"));

// Loads email configuration from appsettings.json.
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

// Bind CacheSettings section from appsettings.json.
builder.Services.Configure<CacheSettings>(
    builder.Configuration.GetSection("CacheSettings"));

//telling aspnet core that we have rate limiter
builder.Services.AddRateLimiter(options =>
{
    //Whenever you reject a request because of rate limiting, execute this code
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            success = false,
            message = "Too many login attempts. Please try again later."
        }, cancellationToken);
    };

    //Login policy
    options.AddPolicy("LoginPolicy", context =>
    {
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: ipAddress, //Create one bucket for every unique IP address
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromSeconds(10),
                SegmentsPerWindow = 6,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });

    // Read Policy
    options.AddPolicy("ReadPolicy", context =>
    {
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ipAddress, // Create one bucket for every unique IP address
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 50,
                Window = TimeSpan.FromSeconds(10),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });
});


#endregion

#region Database Configuration

// Registers Entity Framework Core.
//
// Reads the SQL Server connection string from appsettings.json
// and creates AppDbContext whenever it is required.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

#endregion

#region Dependency Injection

//Registers ASP.NET Core's built-in in-memory cache.
builder.Services.AddMemoryCache();
// Registers our cache abstraction with its implementation.
builder.Services.AddScoped<ICacheService, MemoryCacheService>();

// Registers ASP.NET Core's password hashing service.
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// Repository registrations
builder.Services.AddScoped<IUserRepository, UserRepository>();

// Service registrations
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IPasswordGenerator, PasswordGenerator>();
builder.Services.AddScoped<IUserService, UserService>();

//rate limiting config takes the value from the appsettings.json
builder.Services.Configure<RateLimitSettings>(builder.Configuration.GetSection("RateLimiting"));

#endregion

#region JWT Authentication

// Configures JWT authentication.
//
// Every request containing an Authorization header
// will automatically be validated before reaching the controller.
builder.Services.AddAuthentication(options =>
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
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],

        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                builder.Configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("JWT Key is not configured.")))
    };
});

#endregion

#region FluentValidation

// Automatically executes FluentValidation validators
// before controller actions are called.
builder.Services.AddFluentValidationAutoValidation();

// Scans the assembly and registers every validator automatically.
builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

#endregion

var app = builder.Build();

#region Middleware Pipeline

// Global exception handler.
app.UseMiddleware<ExceptionMiddleware>();

// Enable Swagger only while developing.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Redirect HTTP requests to HTTPS.
// app.UseHttpsRedirection();

// Creates the default Super Admin if one does not already exist.
await DatabaseSeeder.SeedSuperAdminAsync(app);

// Authentication:
//
// 1. Reads the JWT token from the Authorization header.
// 2. Verifies the signature, issuer, audience and expiry.
// 3. Creates HttpContext.User if the token is valid.
app.UseAuthentication();

// Authorization:
//
// Checks attributes like:
// [Authorize]
// [Authorize(Roles = "Admin")]
// If authorization fails, the controller action never executes.
app.UseAuthorization();

//Rate Limiting middleware
//Built-in middleware provided by Microsoft.
app.UseRateLimiter();

// Maps controller endpoints.
app.MapControllers();

#endregion

app.Run();