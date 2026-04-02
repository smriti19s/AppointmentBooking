namespace AppointmentBooking.DTOs;

// ─── Auth ──────────────────────────────────────────────────────────────────────
public record LoginRequest(string Username, string Password);

public record LoginResponse(string Token, string Role, string Username);

public record RegisterRequest(string Username, string Password, string Role = "User");

public record RegisterResponse(bool Success, string Message);

// ─── Doctor ───────────────────────────────────────────────────────────────────
public record CreateDoctorRequest(
    string Name,
    string Specialization,
    string Email,
    string Phone);

public record UpdateDoctorRequest(
    string Name,
    string Specialization,
    string Email,
    string Phone,
    bool IsActive);

public record DoctorResponse(
    int Id,
    string Name,
    string Specialization,
    string Email,
    string Phone,
    bool IsActive);

// ─── Slot ─────────────────────────────────────────────────────────────────────
public record CreateSlotRequest(
    int DoctorId,
    DateTime SlotDate,
    TimeSpan StartTime,
    TimeSpan EndTime);

public record SlotResponse(
    int Id,
    int DoctorId,
    string DoctorName,
    DateTime SlotDate,
    TimeSpan StartTime,
    TimeSpan EndTime,
    bool IsBooked);

public record CreateSlotResult(bool Success, string Message, int SlotId = 0);

// ─── Appointment ──────────────────────────────────────────────────────────────
public record BookAppointmentRequest(int SlotId, string? Notes = null);

public record BookAppointmentResult(bool Success, string Message, int AppointmentId = 0);

public record CancelAppointmentResult(bool Success, string Message);

public record AppointmentResponse(
    int Id,
    string PatientName,
    string DoctorName,
    DateTime SlotDate,
    string StartTime,
    string EndTime,
    string Status,
    string? Notes,
    DateTime CreatedAt);
