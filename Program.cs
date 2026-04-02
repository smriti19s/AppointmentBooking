using AppointmentBooking.Data;
using AppointmentBooking.DTOs;
using AppointmentBooking.Middleware;
using AppointmentBooking.Models;
using AppointmentBooking.Repositories;
using AppointmentBooking.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ─── Serilog ──────────────────────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// ─── Services ─────────────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Appointment Booking API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter: Bearer {your JWT token}"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

// ─── JWT Auth ─────────────────────────────────────────────────────────────────
var jwtKey = builder.Configuration["Jwt:Key"] ?? "SuperSecretKey_ChangeInProduction_32chars!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "AppointmentBookingAPI";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

// ─── DI Registrations ────────────────────────────────────────────────────────
builder.Services.AddSingleton<DbConnectionFactory>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IDoctorRepository, DoctorRepository>();
builder.Services.AddScoped<IAppointmentSlotRepository, AppointmentSlotRepository>();
builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<ISlotService, SlotService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();

var app = builder.Build();

// ─── Middleware ────────────────────────────────────────────────────────────────
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();

// ─── DB Init ─────────────────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<DbConnectionFactory>();
    await factory.InitializeDatabaseAsync();
}

// ══════════════════════════════════════════════════════════════════════════════
// AUTH ENDPOINTS
// ══════════════════════════════════════════════════════════════════════════════

app.MapPost("/api/auth/login", async (LoginRequest req, IAuthService authService) =>
{
    var result = await authService.LoginAsync(req);
    return result is null ? Results.Unauthorized() : Results.Ok(result);
})
.WithName("Login")
.WithTags("Auth");

app.MapPost("/api/auth/register", async (RegisterRequest req, IAuthService authService) =>
{
    var result = await authService.RegisterAsync(req);
    return result.Success ? Results.Ok(result) : Results.BadRequest(result);
})
.WithName("Register")
.WithTags("Auth");


// ══════════════════════════════════════════════════════════════════════════════
// DOCTOR ENDPOINTS
// ══════════════════════════════════════════════════════════════════════════════

app.MapGet("/api/doctors", async (IDoctorService doctorService) =>
{
    var list = await doctorService.GetAllAsync();
    return Results.Ok(list);
})
.RequireAuthorization()
.WithTags("Doctors");

app.MapGet("/api/doctors/{id:int}", async (int id, IDoctorService doctorService) =>
{
    var doctor = await doctorService.GetByIdAsync(id);
    return doctor is null ? Results.NotFound() : Results.Ok(doctor);
})
.RequireAuthorization()
.WithTags("Doctors");

app.MapPost("/api/doctors", [Authorize(Roles = "Admin")] async (CreateDoctorRequest req, IDoctorService doctorService) =>
{
    var result = await doctorService.CreateAsync(req);
    return Results.Created($"/api/doctors/{result.Id}", result);
})
.WithTags("Doctors");

app.MapPut("/api/doctors/{id:int}", [Authorize(Roles = "Admin")] async (int id, UpdateDoctorRequest req, IDoctorService doctorService) =>
{
    var result = await doctorService.UpdateAsync(id, req);
    return result is null ? Results.NotFound() : Results.Ok(result);
})
.WithTags("Doctors");

app.MapDelete("/api/doctors/{id:int}", [Authorize(Roles = "Admin")] async (int id, IDoctorService doctorService) =>
{
    var deleted = await doctorService.DeleteAsync(id);
    return deleted ? Results.NoContent() : Results.NotFound();
})
.WithTags("Doctors");


// ══════════════════════════════════════════════════════════════════════════════
// SLOT ENDPOINTS
// ══════════════════════════════════════════════════════════════════════════════

app.MapGet("/api/slots/doctor/{doctorId:int}", async (int doctorId, ISlotService slotService) =>
{
    var list = await slotService.GetByDoctorIdAsync(doctorId);
    return Results.Ok(list);
})
.RequireAuthorization()
.WithTags("Slots");

app.MapPost("/api/slots", [Authorize(Roles = "Admin")] async (CreateSlotRequest req, ISlotService slotService) =>
{
    var result = await slotService.CreateAsync(req);
    return result.Success ? Results.Created($"/api/slots/{result.SlotId}", result) : Results.BadRequest(result);
})
.WithTags("Slots");

app.MapDelete("/api/slots/{id:int}", [Authorize(Roles = "Admin")] async (int id, ISlotService slotService) =>
{
    var deleted = await slotService.DeleteAsync(id);
    return deleted ? Results.NoContent() : Results.NotFound();
})
.WithTags("Slots");


// ══════════════════════════════════════════════════════════════════════════════
// APPOINTMENT ENDPOINTS
// ══════════════════════════════════════════════════════════════════════════════

app.MapGet("/api/appointments/my", [Authorize(Roles = "User")] async (HttpContext ctx, IAppointmentService apptService) =>
{
    var userId = int.Parse(ctx.User.FindFirst("userId")!.Value);
    var list = await apptService.GetByUserIdAsync(userId);
    return Results.Ok(list);
})
.WithTags("Appointments");

app.MapPost("/api/appointments/book", [Authorize(Roles = "User")] async (BookAppointmentRequest req, HttpContext ctx, IAppointmentService apptService) =>
{
    var userId = int.Parse(ctx.User.FindFirst("userId")!.Value);
    var result = await apptService.BookAsync(userId, req);
    return result.Success ? Results.Created($"/api/appointments/{result.AppointmentId}", result) : Results.BadRequest(result);
})
.WithTags("Appointments");

app.MapPut("/api/appointments/{id:int}/cancel", [Authorize(Roles = "User")] async (int id, HttpContext ctx, IAppointmentService apptService) =>
{
    var userId = int.Parse(ctx.User.FindFirst("userId")!.Value);
    var result = await apptService.CancelAsync(id, userId);
    return result.Success ? Results.Ok(result) : Results.BadRequest(result);
})
.WithTags("Appointments");

app.MapGet("/api/appointments", [Authorize(Roles = "Admin")] async (IAppointmentService apptService) =>
{
    var list = await apptService.GetAllAsync();
    return Results.Ok(list);
})
.WithTags("Appointments");

Console.WriteLine(BCrypt.Net.BCrypt.HashPassword("Admin@123"));


app.Run();