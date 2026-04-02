-- ============================================================
-- Appointment Booking System - MySQL Database Script
-- ============================================================

CREATE DATABASE IF NOT EXISTS AppointmentBookingDB;
USE AppointmentBookingDB;

-- ─── Users ────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS Users (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Username VARCHAR(100) NOT NULL UNIQUE,
    PasswordHash VARCHAR(256) NOT NULL,
    Role VARCHAR(20) NOT NULL DEFAULT 'User',   -- Admin | User | Doctor
    DoctorId INT NULL,                           -- linked doctor (role=Doctor only)
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ─── Doctors ──────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS Doctors (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(150) NOT NULL,
    Specialization VARCHAR(100) NOT NULL,
    Email VARCHAR(150) NOT NULL,
    Phone VARCHAR(20) NOT NULL,
    IsActive TINYINT(1) NOT NULL DEFAULT 1,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ─── AppointmentSlots ─────────────────────────────────────────
CREATE TABLE IF NOT EXISTS AppointmentSlots (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    DoctorId INT NOT NULL,
    SlotDate DATE NOT NULL,
    StartTime TIME NOT NULL,
    EndTime TIME NOT NULL,
    IsBooked TINYINT(1) NOT NULL DEFAULT 0,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (DoctorId) REFERENCES Doctors(Id) ON DELETE CASCADE
);

-- ─── Appointments ─────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS Appointments (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    UserId INT NOT NULL,
    DoctorId INT NOT NULL,
    SlotId INT NOT NULL,
    Status VARCHAR(20) NOT NULL DEFAULT 'Scheduled',  -- Scheduled | Cancelled | Completed
    Notes TEXT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (UserId) REFERENCES Users(Id),
    FOREIGN KEY (DoctorId) REFERENCES Doctors(Id),
    FOREIGN KEY (SlotId) REFERENCES AppointmentSlots(Id)
);

-- ─── Seed Data ────────────────────────────────────────────────

-- Admin user: password is Admin@123
INSERT IGNORE INTO Users (Username, PasswordHash, Role)
VALUES ('admin', '$2a$11$N9qo8uLOickgx2ZMRZoMyeIjZAgcfl7p92ldGxad68LJZdL17lhWy', 'Admin');

-- Sample doctors
INSERT IGNORE INTO Doctors (Id, Name, Specialization, Email, Phone)
VALUES
  (1, 'Dr. Priya Sharma',   'Cardiology',      'priya.sharma@hospital.com',   '9876543210'),
  (2, 'Dr. Ravi Kumar',     'Neurology',       'ravi.kumar@hospital.com',     '9876543211'),
  (3, 'Dr. Ananya Reddy',   'Orthopedics',     'ananya.reddy@hospital.com',   '9876543212');

-- Sample slots (today + tomorrow; adjust dates as needed)
INSERT IGNORE INTO AppointmentSlots (DoctorId, SlotDate, StartTime, EndTime)
VALUES
  (1, CURDATE() + INTERVAL 1 DAY, '09:00:00', '09:30:00'),
  (1, CURDATE() + INTERVAL 1 DAY, '09:30:00', '10:00:00'),
  (2, CURDATE() + INTERVAL 1 DAY, '11:00:00', '11:30:00'),
  (3, CURDATE() + INTERVAL 2 DAY, '14:00:00', '14:30:00');

-- Sample patient user: password is User@123
INSERT IGNORE INTO Users (Username, PasswordHash, Role)
VALUES ('patient1', '$2a$11$K4R7YSHhN5pMz9qQcBFKxuB4wLJkI2mDCwVeNX8vUq7TXhqrR3P5K', 'User');
