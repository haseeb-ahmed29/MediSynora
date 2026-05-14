using Microsoft.EntityFrameworkCore;

namespace MediSynora.Data;

public static class SchemaInitializer
{
    public static async Task ApplyPortalSchemaAsync(this MediSynoraDbContext context)
    {
        await context.Database.ExecuteSqlRawAsync(@"
IF COL_LENGTH('Appointments', 'Symptoms') IS NULL
    ALTER TABLE Appointments ADD Symptoms nvarchar(1200) NULL;
IF COL_LENGTH('Appointments', 'AdminNotes') IS NULL
    ALTER TABLE Appointments ADD AdminNotes nvarchar(500) NULL;
IF COL_LENGTH('Appointments', 'ApprovedAt') IS NULL
    ALTER TABLE Appointments ADD ApprovedAt datetime2 NULL;
IF COL_LENGTH('Appointments', 'ApprovedByUserId') IS NULL
    ALTER TABLE Appointments ADD ApprovedByUserId nvarchar(450) NULL;
");

        await context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID('DoctorAvailabilities', 'U') IS NULL
BEGIN
    CREATE TABLE DoctorAvailabilities (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DoctorAvailabilities PRIMARY KEY,
        DoctorId int NOT NULL,
        DayOfWeek nvarchar(20) NOT NULL,
        StartTime nvarchar(20) NOT NULL,
        EndTime nvarchar(20) NOT NULL,
        IsActive bit NOT NULL CONSTRAINT DF_DoctorAvailabilities_IsActive DEFAULT(1),
        CONSTRAINT FK_DoctorAvailabilities_Doctors_DoctorId FOREIGN KEY (DoctorId) REFERENCES Doctors(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_DoctorAvailabilities_DoctorId ON DoctorAvailabilities(DoctorId);
END
");

        await context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID('MedicalReports', 'U') IS NULL
BEGIN
    CREATE TABLE MedicalReports (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_MedicalReports PRIMARY KEY,
        PatientId int NOT NULL,
        AppointmentId int NULL,
        Title nvarchar(160) NOT NULL,
        ReportType nvarchar(80) NOT NULL,
        FilePath nvarchar(500) NOT NULL,
        ContentType nvarchar(120) NOT NULL,
        FileSize nvarchar(50) NOT NULL,
        Notes nvarchar(500) NULL,
        UploadedAt datetime2 NOT NULL,
        CONSTRAINT FK_MedicalReports_Patients_PatientId FOREIGN KEY (PatientId) REFERENCES Patients(Id) ON DELETE CASCADE,
        CONSTRAINT FK_MedicalReports_Appointments_AppointmentId FOREIGN KEY (AppointmentId) REFERENCES Appointments(Id) ON DELETE SET NULL
    );
    CREATE INDEX IX_MedicalReports_PatientId ON MedicalReports(PatientId);
    CREATE INDEX IX_MedicalReports_AppointmentId ON MedicalReports(AppointmentId);
END
");

        await context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID('VideoCallSessions', 'U') IS NULL
BEGIN
    CREATE TABLE VideoCallSessions (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_VideoCallSessions PRIMARY KEY,
        AppointmentId int NOT NULL,
        Provider nvarchar(120) NOT NULL,
        RoomName nvarchar(160) NOT NULL,
        JoinUrl nvarchar(500) NULL,
        CreatedAt datetime2 NOT NULL,
        StartedAt datetime2 NULL,
        EndedAt datetime2 NULL,
        CONSTRAINT FK_VideoCallSessions_Appointments_AppointmentId FOREIGN KEY (AppointmentId) REFERENCES Appointments(Id) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX IX_VideoCallSessions_AppointmentId ON VideoCallSessions(AppointmentId);
END
");
    }
}
