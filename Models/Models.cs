namespace AppointmentBooking.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "User"; // Admin | User | Doctor
    public int? DoctorId { get; set; }         // linked doctor (if role = Doctor)
    public DateTime CreatedAt { get; set; }
}

public class Doctor
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

public class AppointmentSlot
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public DateTime SlotDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public bool IsBooked { get; set; } = false;
    public DateTime CreatedAt { get; set; }
}

public class Appointment
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int DoctorId { get; set; }
    public int SlotId { get; set; }
    public string Status { get; set; } = "Scheduled"; // Scheduled | Cancelled | Completed
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    // Joined fields (not DB columns)
    public string? PatientName { get; set; }
    public string? DoctorName { get; set; }
    public DateTime? SlotDate { get; set; }
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
}
