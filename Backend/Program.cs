using ControlLaboratorio.API.Data;
using ControlLaboratorio.API.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ControlLaboratorioConnection")));

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        b => b.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    try
    {
        db.Database.EnsureCreated();

        db.Database.ExecuteSqlRaw(@"
            IF COL_LENGTH('Sesiones', 'HoraLimite') IS NULL
            BEGIN ALTER TABLE Sesiones ADD HoraLimite DATETIME2 NULL END

            IF COL_LENGTH('Alumnos', 'Telefono') IS NULL
            BEGIN ALTER TABLE Alumnos ADD Telefono NVARCHAR(20) NULL END

            IF COL_LENGTH('Alumnos', 'CorreoInstitucional') IS NULL
            BEGIN ALTER TABLE Alumnos ADD CorreoInstitucional NVARCHAR(100) NULL END

            IF COL_LENGTH('Alumnos', 'CorreoPersonal') IS NULL
            BEGIN ALTER TABLE Alumnos ADD CorreoPersonal NVARCHAR(100) NULL END

            IF COL_LENGTH('Equipos', 'PosicionMapa') IS NULL
            BEGIN ALTER TABLE Equipos ADD PosicionMapa INT NULL END

            IF COL_LENGTH('Equipos', 'ComandoPendiente') IS NULL
            BEGIN ALTER TABLE Equipos ADD ComandoPendiente NVARCHAR(20) NULL END

            -- Tabla Laboratorios
            IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Laboratorios' AND xtype='U')
            BEGIN
                CREATE TABLE Laboratorios (
                    LaboratorioID INT IDENTITY(1,1) PRIMARY KEY,
                    Nombre NVARCHAR(100) NOT NULL,
                    Descripcion NVARCHAR(255) NOT NULL DEFAULT '',
                    Activo BIT NOT NULL DEFAULT 1,
                    CreadoEn DATETIME2 NOT NULL DEFAULT GETDATE()
                )
            END

            -- Columna LaboratorioID en AdminUsers
            IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='AdminUsers' AND xtype='U')
            BEGIN
                CREATE TABLE AdminUsers (
                    AdminUserID INT IDENTITY(1,1) PRIMARY KEY,
                    Username NVARCHAR(50) NOT NULL UNIQUE,
                    PasswordHash NVARCHAR(255) NOT NULL,
                    NombreCompleto NVARCHAR(100) NOT NULL DEFAULT '',
                    Email NVARCHAR(100) NOT NULL DEFAULT '',
                    Rol NVARCHAR(20) NOT NULL DEFAULT 'admin',
                    Activo BIT NOT NULL DEFAULT 1,
                    CreadoEn DATETIME2 NOT NULL DEFAULT GETDATE(),
                    LaboratorioID INT NULL
                )
            END
            ELSE IF COL_LENGTH('AdminUsers', 'LaboratorioID') IS NULL
            BEGIN ALTER TABLE AdminUsers ADD LaboratorioID INT NULL END

            -- Columna LaboratorioID en Equipos
            IF COL_LENGTH('Equipos', 'LaboratorioID') IS NULL
            BEGIN ALTER TABLE Equipos ADD LaboratorioID INT NULL END

            -- Columna LaboratorioID en Alumnos
            IF COL_LENGTH('Alumnos', 'LaboratorioID') IS NULL
            BEGIN ALTER TABLE Alumnos ADD LaboratorioID INT NULL END

            -- CREAR RELACIONES (FOREIGN KEYS) si no existen
            IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AdminUsers_Laboratorios')
            BEGIN ALTER TABLE AdminUsers ADD CONSTRAINT FK_AdminUsers_Laboratorios FOREIGN KEY (LaboratorioID) REFERENCES Laboratorios(LaboratorioID) ON DELETE SET NULL END

            IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Equipos_Laboratorios')
            BEGIN ALTER TABLE Equipos ADD CONSTRAINT FK_Equipos_Laboratorios FOREIGN KEY (LaboratorioID) REFERENCES Laboratorios(LaboratorioID) ON DELETE SET NULL END

            IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Alumnos_Laboratorios')
            BEGIN ALTER TABLE Alumnos ADD CONSTRAINT FK_Alumnos_Laboratorios FOREIGN KEY (LaboratorioID) REFERENCES Laboratorios(LaboratorioID) ON DELETE SET NULL END

            -- Tabla MapasLaboratorio
            IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='MapasLaboratorio' AND xtype='U')
            BEGIN
                CREATE TABLE MapasLaboratorio (
                    MapaID INT IDENTITY(1,1) PRIMARY KEY,
                    Nombre NVARCHAR(100) NOT NULL DEFAULT 'Mapa sin nombre',
                    Filas INT NOT NULL DEFAULT 5,
                    Columnas INT NOT NULL DEFAULT 8,
                    LayoutJson NVARCHAR(MAX) NOT NULL DEFAULT '[]',
                    CreadoEn DATETIME2 NOT NULL DEFAULT GETDATE(),
                    LaboratorioID INT NULL
                )
            END

            -- Columna MapaID en Laboratorios (referencia al mapa asignado)
            IF COL_LENGTH('Laboratorios', 'MapaID') IS NULL
            BEGIN ALTER TABLE Laboratorios ADD MapaID INT NULL END
        ");

        // Seed superadmin si no existe
        if (!db.AdminUsers.Any())
        {
            db.AdminUsers.Add(new AdminUser
            {
                Username = "claudioqy",
                PasswordHash = ApplicationDbContext.HashPassword("BVE@Super2025"),
                NombreCompleto = "Claudio Quello (Desarrollador)",
                Email = "claudio@bve.com",
                Rol = "superadmin",
                Activo = true,
                LaboratorioID = null // El superadmin no tiene laboratorio fijo
            });
            db.SaveChanges();
        }
    }
    catch { }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();
app.Run();
