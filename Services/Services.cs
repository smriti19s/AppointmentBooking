using AppointmentBooking.DTOs;
using AppointmentBooking.Models;
using AppointmentBooking.Repositories;
using BCrypt.Net;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace AppointmentBooking.Services;

// ─── Auth Service ─────────────────────────────────────────────────────────────
public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request);
    Task<RegisterResponse> RegisterAsync(RegisterRequest request);
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IConfiguration _config;

    public AuthService(IUserRepository userRepo, IConfiguration config)
    {
        _userRepo = userRepo;
        _config = config;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var user = await _userRepo.GetByUsernameAsync(request.Username);
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            Log.Warning("Failed login attempt for username: {Username}", request.Username);
            return null;
        }

        var token = GenerateToken(user);
        Log.Information("User {Username} logged in with role {Role}", user.Username, user.Role);
        return new LoginResponse(token, user.Role, user.Username);
    }

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request)
    {
        var existing = await _userRepo.GetByUsernameAsync(request.Username);
        if (existing is not null)
            return new RegisterResponse(false, "Username already exists.");

        var allowedRoles = new[] { "User", "Admin", "Doctor" };
        if (!allowedRoles.Contains(request.Role))
            return new RegisterResponse(false, "Invalid role. Allowed: User, Admin, Doctor");

        var user = new User
        {
            Username = request.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = request.Role,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepo.CreateAsync(user);
        Log.Information("New user registered: {Username} with role {Role}", user.Username, user.Role);
        return new RegisterResponse(true, "User registered successfully.");
    }

    private string GenerateToken(User user)
    {
        var key = _config["Jwt:Key"] ?? "SuperSecretKey_ChangeInProduction_32chars!";
        var issuer = _config["Jwt:Issuer"] ?? "AppointmentBookingAPI";
        var expireHours = int.Parse(_config["Jwt:ExpireHours"] ?? "24");

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Username),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, user.Role),
            new("userId", user.Id.ToString())
        };

        if (user.DoctorId.HasValue)
            claims.Add(new Claim("doctorId", user.DoctorId.Value.ToString()));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(expireHours),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

// ─── Doctor Service ───────────────────────────────────────────────────────────
public interface IDoctorService
{
    Task<IEnumerable<DoctorResponse>> GetAllAsync();
    Task<DoctorResponse?> GetByIdAsync(int id);
    Task<DoctorResponse> CreateAsync(CreateDoctorRequest request);
    Task<DoctorResponse?> UpdateAsync(int id, UpdateDoctorRequest request);
    Task<bool> DeleteAsync(int id);
}

public class DoctorService : IDoctorService
{
    private readonly IDoctorRepository _repo;
    public DoctorService(IDoctorRepository repo) => _repo = repo;

    public async Task<IEnumerable<DoctorResponse>> GetAllAsync()
    {
        var doctors = await _repo.GetAllAsync();
        return doctors.Select(ToResponse);
    }

    public async Task<DoctorResponse?> GetByIdAsync(int id)
    {
        var doctor = await _repo.GetByIdAsync(id);
        return doctor is null ? null : ToResponse(doctor);
    }

    public async Task<DoctorResponse> CreateAsync(CreateDoctorRequest request)
    {
        var doctor = new Doctor
        {
            Name = request.Name,
            Specialization = request.Specialization,
            Email = request.Email,
            Phone = request.Phone,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        doctor.Id = await _repo.CreateAsync(doctor);
        Log.Information("Doctor created: {Name}", doctor.Name);
        return ToResponse(doctor);
    }

    public async Task<DoctorResponse?> UpdateAsync(int id, UpdateDoctorRequest request)
    {
        var existing = await _repo.GetByIdAsync(id);
        if (existing is null) return null;

        existing.Name = request.Name;
        existing.Specialization = request.Specialization;
        existing.Email = request.Email;
        existing.Phone = request.Phone;
        existing.IsActive = request.IsActive;

        await _repo.UpdateAsync(existing);
        return ToResponse(existing);
    }

    public async Task<bool> DeleteAsync(int id) => await _repo.DeleteAsync(id);

    private static DoctorResponse ToResponse(Doctor d) =>
        new(d.Id, d.Name, d.Specialization, d.Email, d.Phone, d.IsActive);
}

// ─── Slot Service ─────────────────────────────────────────────────────────────
public interface ISlotService
{
    Task<IEnumerable<SlotResponse>> GetByDoctorIdAsync(int doctorId);
    Task<CreateSlotResult> CreateAsync(CreateSlotRequest request);
    Task<bool> DeleteAsync(int id);
}

public class SlotService : ISlotService
{
    private readonly IAppointmentSlotRepository _slotRepo;
    private readonly IDoctorRepository _doctorRepo;

    public SlotService(IAppointmentSlotRepository slotRepo, IDoctorRepository doctorRepo)
    {
        _slotRepo = slotRepo;
        _doctorRepo = doctorRepo;
    }

    public async Task<IEnumerable<SlotResponse>> GetByDoctorIdAsync(int doctorId)
    {
        var slots = await _slotRepo.GetByDoctorIdAsync(doctorId);
        var doctor = await _doctorRepo.GetByIdAsync(doctorId);
        return slots.Select(s => new SlotResponse(
            s.Id, s.DoctorId, doctor?.Name ?? "Unknown",
            s.SlotDate, s.StartTime, s.EndTime, s.IsBooked));
    }

    public async Task<CreateSlotResult> CreateAsync(CreateSlotRequest request)
    {
        var doctor = await _doctorRepo.GetByIdAsync(request.DoctorId);
        if (doctor is null)
            return new CreateSlotResult(false, "Doctor not found.");

        if (request.StartTime >= request.EndTime)
            return new CreateSlotResult(false, "Start time must be before end time.");

        var slot = new AppointmentSlot
        {
            DoctorId = request.DoctorId,
            SlotDate = request.SlotDate.Date,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            IsBooked = false,
            CreatedAt = DateTime.UtcNow
        };

        var id = await _slotRepo.CreateAsync(slot);
        Log.Information("Slot created for Doctor {DoctorId} on {Date}", request.DoctorId, request.SlotDate);
        return new CreateSlotResult(true, "Slot created successfully.", id);
    }

    public async Task<bool> DeleteAsync(int id) => await _slotRepo.DeleteAsync(id);
}

// ─── Appointment Service ──────────────────────────────────────────────────────
public interface IAppointmentService
{
    Task<IEnumerable<AppointmentResponse>> GetAllAsync();
    Task<IEnumerable<AppointmentResponse>> GetByUserIdAsync(int userId);
    Task<IEnumerable<AppointmentResponse>> GetScheduleByDoctorIdAsync(int doctorId);
    Task<BookAppointmentResult> BookAsync(int userId, BookAppointmentRequest request);
    Task<CancelAppointmentResult> CancelAsync(int appointmentId, int userId);
}

public class AppointmentService : IAppointmentService
{
    private readonly IAppointmentRepository _apptRepo;
    private readonly IAppointmentSlotRepository _slotRepo;

    public AppointmentService(IAppointmentRepository apptRepo, IAppointmentSlotRepository slotRepo)
    {
        _apptRepo = apptRepo;
        _slotRepo = slotRepo;
    }

    public async Task<IEnumerable<AppointmentResponse>> GetAllAsync()
    {
        var list = await _apptRepo.GetAllAsync();
        return list.Select(ToResponse);
    }

    public async Task<IEnumerable<AppointmentResponse>> GetByUserIdAsync(int userId)
    {
        var list = await _apptRepo.GetByUserIdAsync(userId);
        return list.Select(ToResponse);
    }

    public async Task<IEnumerable<AppointmentResponse>> GetScheduleByDoctorIdAsync(int doctorId)
    {
        var list = await _apptRepo.GetByDoctorIdAsync(doctorId);
        return list.Select(ToResponse);
    }

    public async Task<BookAppointmentResult> BookAsync(int userId, BookAppointmentRequest request)
    {
        var slot = await _slotRepo.GetByIdAsync(request.SlotId);
        if (slot is null)
            return new BookAppointmentResult(false, "Slot not found.");
        if (slot.IsBooked)
            return new BookAppointmentResult(false, "Slot is already booked.");
        if (slot.SlotDate < DateTime.Today)
            return new BookAppointmentResult(false, "Cannot book a past slot.");

        var appointment = new Appointment
        {
            UserId = userId,
            DoctorId = slot.DoctorId,
            SlotId = slot.Id,
            Status = "Scheduled",
            Notes = request.Notes,
            CreatedAt = DateTime.UtcNow
        };

        var id = await _apptRepo.CreateAsync(appointment);
        await _slotRepo.MarkBookedAsync(slot.Id, true);

        Log.Information("Appointment booked: User {UserId} → Slot {SlotId}", userId, slot.Id);
        return new BookAppointmentResult(true, "Appointment booked successfully.", id);
    }

    public async Task<CancelAppointmentResult> CancelAsync(int appointmentId, int userId)
    {
        var appt = await _apptRepo.GetByIdAsync(appointmentId);
        if (appt is null)
            return new CancelAppointmentResult(false, "Appointment not found.");
        if (appt.UserId != userId)
            return new CancelAppointmentResult(false, "You can only cancel your own appointments.");
        if (appt.Status == "Cancelled")
            return new CancelAppointmentResult(false, "Appointment is already cancelled.");

        await _apptRepo.UpdateStatusAsync(appointmentId, "Cancelled");
        await _slotRepo.MarkBookedAsync(appt.SlotId, false);

        Log.Information("Appointment {Id} cancelled by User {UserId}", appointmentId, userId);
        return new CancelAppointmentResult(true, "Appointment cancelled successfully.");
    }

    private static AppointmentResponse ToResponse(Appointment a) => new(
        a.Id,
        a.PatientName ?? "Unknown",
        a.DoctorName ?? "Unknown",
        a.SlotDate ?? DateTime.MinValue,
        a.StartTime?.ToString(@"hh\:mm") ?? "",
        a.EndTime?.ToString(@"hh\:mm") ?? "",
        a.Status,
        a.Notes,
        a.CreatedAt);
}
