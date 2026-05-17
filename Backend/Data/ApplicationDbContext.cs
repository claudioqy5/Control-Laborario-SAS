using ControlLaboratorio.API.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace ControlLaboratorio.API.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Alumno> Alumnos { get; set; }
        public DbSet<Equipo> Equipos { get; set; }
        public DbSet<Sesion> Sesiones { get; set; }
        public DbSet<AdminUser> AdminUsers { get; set; }
        public DbSet<Laboratorio> Laboratorios { get; set; }
        public DbSet<MapaLaboratorio> MapasLaboratorio { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Alumno>()
                .HasIndex(a => a.CodigoUniversitario)
                .IsUnique();

            modelBuilder.Entity<Equipo>()
                .HasIndex(e => e.NombreRed)
                .IsUnique();

            modelBuilder.Entity<Sesion>()
                .HasIndex(s => s.Fecha);

            modelBuilder.Entity<Sesion>()
                .HasIndex(s => s.AlumnoID);

            modelBuilder.Entity<AdminUser>()
                .HasIndex(a => a.Username)
                .IsUnique();

            // Laboratorio <-> MapaLaboratorio (1:1, sin cascade para evitar ciclos)
            modelBuilder.Entity<Laboratorio>()
                .HasOne(l => l.Mapa)
                .WithOne(m => m.Laboratorio!)
                .HasForeignKey<Laboratorio>(l => l.MapaID)
                .OnDelete(DeleteBehavior.SetNull);

            // Laboratorio -> AdminUsers (sin cascade para evitar ciclos)
            modelBuilder.Entity<AdminUser>()
                .HasOne(a => a.Laboratorio)
                .WithMany(l => l.Admins)
                .HasForeignKey(a => a.LaboratorioID)
                .OnDelete(DeleteBehavior.SetNull);

            // Laboratorio -> Equipos
            modelBuilder.Entity<Equipo>()
                .HasOne(e => e.Laboratorio)
                .WithMany(l => l.Equipos)
                .HasForeignKey(e => e.LaboratorioID)
                .OnDelete(DeleteBehavior.SetNull);

            // Laboratorio -> Alumnos
            modelBuilder.Entity<Alumno>()
                .HasOne(a => a.Laboratorio)
                .WithMany(l => l.Alumnos)
                .HasForeignKey(a => a.LaboratorioID)
                .OnDelete(DeleteBehavior.SetNull);
        }

        public static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLower();
        }
    }
}
