using AppointmentBooking.Data;
using AppointmentBooking.Models;
using Dapper;

namespace AppointmentBooking.Repositories;

// ─── User Repository ──────────────────────────────────────────────────────────
public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username);
    Task<User?> GetByIdAsync(int id);
    Task<int> CreateAsync(User user);
}

public class UserRepository : IUserRepository
{
    private readonly DbConnectionFactory _factory;
    public UserRepository(DbConnectionFactory factory) => _factory = factory;

    public async Task<User?> GetByUsernameAsync(string username)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<User>(
            "SELECT * FROM Users WHERE Username = @Username", new { Username = username });
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<User>(
            "SELECT * FROM Users WHERE Id = @Id", new { Id = id });
    }

    public async Task<int> CreateAsync(User user)
    {
        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Users (Username, PasswordHash, Role, DoctorId, CreatedAt)
            VALUES (@Username, @PasswordHash, @Role, @DoctorId, @CreatedAt);
            SELECT LAST_INSERT_ID();", user);
    }
}

// ─── Doctor Repository ────────────────────────────────────────────────────────
public interface IDoctorRepository
{
    Task<IEnumerable<Doctor>> GetAllAsync();
    Task<Doctor?> GetByIdAsync(int id);
    Task<int> CreateAsync(Doctor doctor);
    Task<bool> UpdateAsync(Doctor doctor);
    Task<bool> DeleteAsync(int id);
}

public class DoctorRepository : IDoctorRepository
{
    private readonly DbConnectionFactory _factory;
    public DoctorRepository(DbConnectionFactory factory) => _factory = factory;

    public async Task<IEnumerable<Doctor>> GetAllAsync()
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<Doctor>("SELECT * FROM Doctors WHERE IsActive = 1");
    }

    public async Task<Doctor?> GetByIdAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<Doctor>(
            "SELECT * FROM Doctors WHERE Id = @Id", new { Id = id });
    }

    public async Task<int> CreateAsync(Doctor doctor)
    {
        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Doctors (Name, Specialization, Email, Phone, IsActive, CreatedAt)
            VALUES (@Name, @Specialization, @Email, @Phone, @IsActive, @CreatedAt);
            SELECT LAST_INSERT_ID();", doctor);
    }

    public async Task<bool> UpdateAsync(Doctor doctor)
    {
        using var conn = _factory.CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Doctors SET Name=@Name, Specialization=@Specialization,
            Email=@Email, Phone=@Phone, IsActive=@IsActive WHERE Id=@Id", doctor);
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Doctors SET IsActive=0 WHERE Id=@Id", new { Id = id });
        return rows > 0;
    }
}

// ─── Slot Repository ──────────────────────────────────────────────────────────
public interface IAppointmentSlotRepository
{
    Task<IEnumerable<AppointmentSlot>> GetByDoctorIdAsync(int doctorId);
    Task<AppointmentSlot?> GetByIdAsync(int id);
    Task<int> CreateAsync(AppointmentSlot slot);
    Task<bool> MarkBookedAsync(int id, bool booked);
    Task<bool> DeleteAsync(int id);
}

public class AppointmentSlotRepository : IAppointmentSlotRepository
{
    private readonly DbConnectionFactory _factory;
    public AppointmentSlotRepository(DbConnectionFactory factory) => _factory = factory;

    public async Task<IEnumerable<AppointmentSlot>> GetByDoctorIdAsync(int doctorId)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<AppointmentSlot>(@"
            SELECT * FROM AppointmentSlots
            WHERE DoctorId = @DoctorId AND SlotDate >= CURDATE()
            ORDER BY SlotDate, StartTime", new { DoctorId = doctorId });
    }

    public async Task<AppointmentSlot?> GetByIdAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<AppointmentSlot>(
            "SELECT * FROM AppointmentSlots WHERE Id = @Id", new { Id = id });
    }

    public async Task<int> CreateAsync(AppointmentSlot slot)
    {
        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO AppointmentSlots (DoctorId, SlotDate, StartTime, EndTime, IsBooked, CreatedAt)
            VALUES (@DoctorId, @SlotDate, @StartTime, @EndTime, @IsBooked, @CreatedAt);
            SELECT LAST_INSERT_ID();", slot);
    }

    public async Task<bool> MarkBookedAsync(int id, bool booked)
    {
        using var conn = _factory.CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE AppointmentSlots SET IsBooked = @IsBooked WHERE Id = @Id",
            new { IsBooked = booked, Id = id });
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        var rows = await conn.ExecuteAsync(
            "DELETE FROM AppointmentSlots WHERE Id = @Id AND IsBooked = 0", new { Id = id });
        return rows > 0;
    }
}

// ─── Appointment Repository ───────────────────────────────────────────────────
public interface IAppointmentRepository
{
    Task<IEnumerable<Appointment>> GetAllAsync();
    Task<IEnumerable<Appointment>> GetByUserIdAsync(int userId);
    Task<IEnumerable<Appointment>> GetByDoctorIdAsync(int doctorId);
    Task<Appointment?> GetByIdAsync(int id);
    Task<int> CreateAsync(Appointment appointment);
    Task<bool> UpdateStatusAsync(int id, string status);
}

public class AppointmentRepository : IAppointmentRepository
{
    private readonly DbConnectionFactory _factory;
    public AppointmentRepository(DbConnectionFactory factory) => _factory = factory;

    private const string JoinQuery = @"
        SELECT a.Id, a.UserId, a.DoctorId, a.SlotId, a.Status, a.Notes, a.CreatedAt,
               u.Username AS PatientName, d.Name AS DoctorName,
               s.SlotDate, s.StartTime, s.EndTime
        FROM Appointments a
        INNER JOIN Users u ON a.UserId = u.Id
        INNER JOIN Doctors d ON a.DoctorId = d.Id
        INNER JOIN AppointmentSlots s ON a.SlotId = s.Id";

    public async Task<IEnumerable<Appointment>> GetAllAsync()
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<Appointment>(JoinQuery + " ORDER BY a.CreatedAt DESC");
    }

    public async Task<IEnumerable<Appointment>> GetByUserIdAsync(int userId)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<Appointment>(
            JoinQuery + " WHERE a.UserId = @UserId ORDER BY s.SlotDate, s.StartTime",
            new { UserId = userId });
    }

    public async Task<IEnumerable<Appointment>> GetByDoctorIdAsync(int doctorId)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<Appointment>(
            JoinQuery + " WHERE a.DoctorId = @DoctorId ORDER BY s.SlotDate, s.StartTime",
            new { DoctorId = doctorId });
    }

    public async Task<Appointment?> GetByIdAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<Appointment>(
            JoinQuery + " WHERE a.Id = @Id", new { Id = id });
    }

    public async Task<int> CreateAsync(Appointment appointment)
    {
        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Appointments (UserId, DoctorId, SlotId, Status, Notes, CreatedAt)
            VALUES (@UserId, @DoctorId, @SlotId, @Status, @Notes, @CreatedAt);
            SELECT LAST_INSERT_ID();", appointment);
    }

    public async Task<bool> UpdateStatusAsync(int id, string status)
    {
        using var conn = _factory.CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Appointments SET Status = @Status WHERE Id = @Id",
            new { Status = status, Id = id });
        return rows > 0;
    }
}
