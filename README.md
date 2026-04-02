# Appointment Booking System — .NET 6 Minimal API

A RESTful Appointment Booking System built with .NET 6 Minimal APIs, JWT authentication, MySQL, Dapper (no EF Core), Repository/Service pattern, Serilog logging, and Swagger.

---

## Tech Stack

| Concern | Library |
|---|---|
| Framework | .NET 6 Minimal API |
| ORM | Dapper (no EF Core) |
| Database | MySQL 8 |
| Auth | JWT Bearer (Microsoft.AspNetCore.Authentication.JwtBearer) |
| Password Hashing | BCrypt.Net-Next |
| Logging | Serilog + Console sink |
| Docs | Swashbuckle / Swagger |
| Docker | Multi-stage Dockerfile |

---

## Project Structure

```
AppointmentBooking/
├── Program.cs                  ← All Minimal API endpoints + startup
├── AppointmentBooking.csproj
├── appsettings.json
├── Dockerfile
├── database_script.sql         ← Run this to create & seed MySQL DB
├── AppointmentBooking.postman_collection.json
├── Models/
│   └── Models.cs               ← User, Doctor, AppointmentSlot, Appointment
├── DTOs/
│   └── DTOs.cs                 ← Request/Response records
├── Data/
│   └── DbConnectionFactory.cs  ← MySQL connection factory + DB init
├── Repositories/
│   └── Repositories.cs         ← All repository interfaces + implementations
├── Services/
│   └── Services.cs             ← All service interfaces + implementations
└── Middleware/
    └── GlobalExceptionMiddleware.cs
```

---

## Prerequisites

- [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0)
- MySQL 8.0+
- (Optional) Docker

---

## Setup & Run

### 1. Configure the database

```bash
mysql -u root -p < database_script.sql
```

### 2. Update connection string

Edit `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Port=3306;Database=AppointmentBookingDB;User=root;Password=YOUR_PASSWORD;"
}
```

### 3. Run the application

```bash
cd AppointmentBooking
dotnet restore
dotnet run
```

The API starts at `http://localhost:5000`.  
Swagger UI: `http://localhost:5000/swagger`

---

## Run with Docker

```bash
docker build -t appointment-api .
docker run -p 5000:80 \
  -e ConnectionStrings__DefaultConnection="Server=host.docker.internal;Port=3306;Database=AppointmentBookingDB;User=root;Password=YOUR_PASSWORD;" \
  appointment-api
```

---

## API Endpoints

### Auth — `/api/auth`

| Method | Endpoint | Role | Description |
|---|---|---|---|
| POST | `/api/auth/login` | Public | Login, returns JWT |
| POST | `/api/auth/register` | Public | Register new user |

### Doctors — `/api/doctors`

| Method | Endpoint | Role | Description |
|---|---|---|---|
| GET | `/api/doctors` | Any Auth | List all active doctors |
| GET | `/api/doctors/{id}` | Any Auth | Get doctor by ID |
| POST | `/api/doctors` | Admin | Add new doctor |
| PUT | `/api/doctors/{id}` | Admin | Update doctor |
| DELETE | `/api/doctors/{id}` | Admin | Soft-delete doctor |

### Slots — `/api/slots`

| Method | Endpoint | Role | Description |
|---|---|---|---|
| GET | `/api/slots/doctor/{doctorId}` | Any Auth | Get available slots |
| POST | `/api/slots` | Admin | Create a slot |
| DELETE | `/api/slots/{id}` | Admin | Delete an unbooked slot |

### Appointments — `/api/appointments`

| Method | Endpoint | Role | Description |
|---|---|---|---|
| GET | `/api/appointments/my` | User | My appointments |
| POST | `/api/appointments/book` | User | Book an appointment |
| PUT | `/api/appointments/{id}/cancel` | User | Cancel an appointment |
| GET | `/api/appointments/doctor/{doctorId}/schedule` | Doctor/Admin | Doctor schedule |
| GET | `/api/appointments` | Admin | All appointments |

---

## Default Credentials

| Username | Password | Role |
|---|---|---|
| admin | Admin@123 | Admin |
| patient1 | User@123 | User |

---

## JWT Token Usage

1. Call `POST /api/auth/login` with credentials.
2. Copy the `token` from the response.
3. In Swagger: click **Authorize** → enter `Bearer <token>`.
4. In Postman: set Authorization → Bearer Token.

---

## Role Permissions Summary

| Feature | Admin | User | Doctor |
|---|---|---|---|
| Add/Edit/Delete Doctors | ✅ | ❌ | ❌ |
| Manage Slots | ✅ | ❌ | ❌ |
| Book Appointments | ❌ | ✅ | ❌ |
| Cancel Own Appointments | ❌ | ✅ | ❌ |
| View Own Schedule | ✅ | ❌ | ✅ (own only) |
| View All Appointments | ✅ | ❌ | ❌ |

---

## Environment Variables (for Docker/CI)

| Variable | Description |
|---|---|
| `ConnectionStrings__DefaultConnection` | MySQL connection string |
| `Jwt__Key` | JWT signing secret (min 32 chars) |
| `Jwt__Issuer` | JWT issuer |
| `Jwt__ExpireHours` | Token expiry in hours |
