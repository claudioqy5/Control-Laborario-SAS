using ControlLaboratorio.API.Data;
using ControlLaboratorio.API.Dtos;
using ControlLaboratorio.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ControlLaboratorio.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AuthController(ApplicationDbContext context)
        {
            _context = context;
        }

        // -------------------------------------------------------
        //  LOGIN DE ALUMNOS (para el Agent en las PCs)
        // -------------------------------------------------------
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var alumno = await _context.Alumnos
                .FirstOrDefaultAsync(a => a.CodigoUniversitario == request.CodigoUniversitario && a.DNI == request.DNI);

            if (alumno == null)
                return Unauthorized(new { message = "Credenciales incorrectas." });

            if (!alumno.Estado)
                return Unauthorized(new { message = "El alumno se encuentra inactivo." });

            var equipo = await _context.Equipos
                .FirstOrDefaultAsync(e => e.NombreRed == request.NombreRed);

            if (equipo == null)
            {
                equipo = new Equipo { NombreRed = request.NombreRed, Ubicacion = "Laboratorio Central", Estado = true };
                _context.Equipos.Add(equipo);
                await _context.SaveChangesAsync();
            }

            if (!equipo.Estado)
                return BadRequest(new { message = "Este equipo está fuera de servicio." });

            var sesionActiva = await _context.Sesiones
                .FirstOrDefaultAsync(s => s.EquipoID == equipo.EquipoID && s.HoraFin == null);

            if (sesionActiva != null)
                return BadRequest(new { message = "El equipo ya tiene una sesión activa." });

            var nuevaSesion = new Sesion
            {
                AlumnoID = alumno.AlumnoID,
                EquipoID = equipo.EquipoID,
                Fecha = DateTime.Now.Date,
                HoraInicio = DateTime.Now,
                HoraLimite = DateTime.Now.AddHours(3)
            };

            _context.Sesiones.Add(nuevaSesion);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                sesionId = nuevaSesion.SesionID,
                horaLimite = nuevaSesion.HoraLimite,
                alumno = new
                {
                    nombres = alumno.Nombres,
                    apellidos = $"{alumno.ApellidoPaterno} {alumno.ApellidoMaterno}"
                }
            });
        }

        // -------------------------------------------------------
        //  LOGOUT DE ALUMNOS
        // -------------------------------------------------------
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] LogoutRequest request)
        {
            var sesion = await _context.Sesiones
                .Include(s => s.Alumno)
                .FirstOrDefaultAsync(s => s.SesionID == request.SesionId);

            if (sesion == null)
                return NotFound(new { message = "Sesión no encontrada." });

            sesion.HoraFin = DateTime.Now;

            if (sesion.Alumno != null)
                sesion.Alumno.Estado = false;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Sesión finalizada y alumno desactivado correctamente." });
        }

        // -------------------------------------------------------
        //  LOGIN DE ADMINISTRADORES (para el Panel Web)
        // -------------------------------------------------------
        [HttpPost("admin-login")]
        public async Task<IActionResult> AdminLogin([FromBody] AdminLoginRequest request)
        {
            var hash = ApplicationDbContext.HashPassword(request.Password);
            var user = await _context.AdminUsers
                .FirstOrDefaultAsync(u => u.Username == request.Username && u.PasswordHash == hash && u.Activo);

            if (user == null)
                return Unauthorized(new { message = "Usuario o contraseña incorrectos." });

            return Ok(new
            {
                token = $"bve-token-{user.AdminUserID}-{user.Rol}",
                message = $"Bienvenido, {user.NombreCompleto}",
                rol = user.Rol,
                nombreCompleto = user.NombreCompleto,
                adminUserId = user.AdminUserID,
                laboratorioId = user.LaboratorioID  // null para superadmin
            });
        }

        // -------------------------------------------------------
        //  SESSION STATUS & LIMIT
        // -------------------------------------------------------
        [HttpGet("session-status/{sesionId}")]
        public async Task<IActionResult> GetSessionStatus(int sesionId)
        {
            var sesion = await _context.Sesiones.FindAsync(sesionId);
            if (sesion == null) return NotFound();
            return Ok(new { horaLimite = sesion.HoraLimite, isFinished = sesion.HoraFin != null });
        }

        [HttpPost("set-limit")]
        public async Task<IActionResult> SetSessionLimit([FromBody] SetSessionLimitRequest request)
        {
            var sesion = await _context.Sesiones.FindAsync(request.SesionId);
            if (sesion == null) return NotFound(new { message = "Sesión no encontrada." });
            if (sesion.HoraFin != null) return BadRequest(new { message = "La sesión ya ha finalizado." });

            sesion.HoraLimite = request.NuevaHoraLimite;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Tiempo actualizado.", horaLimite = sesion.HoraLimite });
        }

        // -------------------------------------------------------
        //  COMANDOS REMOTOS (UNLOCK, SHUTDOWN, RESTART, LOCK)
        //  El Agent hace polling a check-remote-command
        // -------------------------------------------------------
        private static readonly Dictionary<string, int> PendingUnlocks = new Dictionary<string, int>();

        [HttpPost("trigger-remote-unlock/{nombreRed}")]
        public async Task<IActionResult> TriggerRemoteUnlock(string nombreRed)
        {
            var equipo = await _context.Equipos.FirstOrDefaultAsync(e => e.NombreRed == nombreRed);
            if (equipo == null) return NotFound(new { message = "Equipo no encontrado." });

            var admin = await _context.Alumnos.FirstOrDefaultAsync(a => a.CodigoUniversitario == "ADMIN");
            if (admin == null)
            {
                admin = new Alumno
                {
                    CodigoUniversitario = "ADMIN",
                    DNI = "00000000",
                    Nombres = "ADMINISTRADOR",
                    ApellidoPaterno = "SISTEMA",
                    ApellidoMaterno = "BVE",
                    CorreoInstitucional = "admin@bve.com",
                    Carrera = "SOPORTE"
                };
                _context.Alumnos.Add(admin);
                await _context.SaveChangesAsync();
            }

            var sesion = new Sesion
            {
                AlumnoID = admin.AlumnoID,
                EquipoID = equipo.EquipoID,
                Fecha = DateTime.Now,
                HoraInicio = DateTime.Now,
                HoraLimite = DateTime.Now.AddHours(5)
            };
            _context.Sesiones.Add(sesion);
            await _context.SaveChangesAsync();

            PendingUnlocks[nombreRed] = sesion.SesionID;
            return Ok(new { message = "Desbloqueo enviado al equipo.", sesionId = sesion.SesionID });
        }

        [HttpGet("check-remote-unlock/{nombreRed}")]
        public IActionResult CheckRemoteUnlock(string nombreRed)
        {
            if (PendingUnlocks.ContainsKey(nombreRed))
            {
                int sesionId = PendingUnlocks[nombreRed];
                PendingUnlocks.Remove(nombreRed);
                return Ok(new { unlock = true, sesionId = sesionId });
            }
            return Ok(new { unlock = false });
        }

        /// <summary>
        /// Envía un comando remoto a un equipo específico.
        /// Comandos válidos: SHUTDOWN, RESTART, LOCK
        /// </summary>
        [HttpPost("send-command/{nombreRed}")]
        public async Task<IActionResult> SendCommand(string nombreRed, [FromBody] RemoteCommandRequest request)
        {
            var validCommands = new[] { "SHUTDOWN", "RESTART", "LOCK" };
            if (!validCommands.Contains(request.Comando?.ToUpper()))
                return BadRequest(new { message = "Comando inválido. Use: SHUTDOWN, RESTART o LOCK." });

            var equipo = await _context.Equipos.FirstOrDefaultAsync(e => e.NombreRed == nombreRed);
            if (equipo == null) return NotFound(new { message = "Equipo no encontrado." });

            equipo.ComandoPendiente = request.Comando!.ToUpper();
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Comando '{request.Comando}' enviado a {nombreRed}." });
        }

        /// <summary>
        /// Envía un comando a TODOS los equipos registrados.
        /// </summary>
        [HttpPost("send-command-all")]
        public async Task<IActionResult> SendCommandAll([FromBody] RemoteCommandRequest request)
        {
            var validCommands = new[] { "SHUTDOWN", "RESTART", "LOCK" };
            if (!validCommands.Contains(request.Comando?.ToUpper()))
                return BadRequest(new { message = "Comando inválido." });

            var equipos = await _context.Equipos.ToListAsync();
            foreach (var eq in equipos)
                eq.ComandoPendiente = request.Comando!.ToUpper();

            await _context.SaveChangesAsync();
            return Ok(new { message = $"Comando '{request.Comando}' enviado a {equipos.Count} equipos." });
        }

        /// <summary>
        /// El Agent llama a este endpoint cada 3s para verificar si tiene comandos pendientes.
        /// </summary>
        [HttpGet("check-remote-command/{nombreRed}")]
        public async Task<IActionResult> CheckRemoteCommand(string nombreRed)
        {
            var equipo = await _context.Equipos.FirstOrDefaultAsync(e => e.NombreRed == nombreRed);
            if (equipo == null) return Ok(new { hasCommand = false });

            if (string.IsNullOrEmpty(equipo.ComandoPendiente))
                return Ok(new { hasCommand = false });

            var comando = equipo.ComandoPendiente;

            // Si el comando es LOCK, también cerramos la sesión activa
            if (comando == "LOCK")
            {
                var sesionActiva = await _context.Sesiones
                    .FirstOrDefaultAsync(s => s.EquipoID == equipo.EquipoID && s.HoraFin == null);
                if (sesionActiva != null)
                {
                    sesionActiva.HoraFin = DateTime.Now;
                    if (sesionActiva.Alumno != null)
                        sesionActiva.Alumno.Estado = false;
                }
            }

            // Limpiar el comando después de enviarlo
            equipo.ComandoPendiente = null;
            await _context.SaveChangesAsync();

            return Ok(new { hasCommand = true, comando });
        }
    }

    public class RemoteCommandRequest
    {
        public string? Comando { get; set; }
    }
}
