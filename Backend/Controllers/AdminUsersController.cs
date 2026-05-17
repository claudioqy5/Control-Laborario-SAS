using ControlLaboratorio.API.Data;
using ControlLaboratorio.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ControlLaboratorio.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AdminUsersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AdminUsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET /api/adminusers - Lista todos los admins (solo superadmin)
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var users = await _context.AdminUsers
                .Include(u => u.Laboratorio)
                .OrderBy(u => u.CreadoEn)
                .Select(u => new
                {
                    u.AdminUserID,
                    u.Username,
                    u.NombreCompleto,
                    u.Email,
                    u.Rol,
                    u.Activo,
                    u.CreadoEn,
                    u.LaboratorioID,
                    LaboratorioNombre = u.Laboratorio != null ? u.Laboratorio.Nombre : null
                })
                .ToListAsync();
            return Ok(users);
        }

        // POST /api/adminusers - Crear nuevo admin
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateAdminUserRequest request)
        {
            if (await _context.AdminUsers.AnyAsync(u => u.Username == request.Username))
                return Conflict(new { message = "El nombre de usuario ya está en uso." });

            // No se puede crear otro superadmin por API
            if (request.Rol == "superadmin")
                return BadRequest(new { message = "No se puede crear un superadmin por esta vía." });

            var user = new AdminUser
            {
                Username = request.Username,
                PasswordHash = ApplicationDbContext.HashPassword(request.Password),
                NombreCompleto = request.NombreCompleto,
                Email = request.Email ?? "",
                Rol = request.Rol ?? "admin",
                Activo = true,
                LaboratorioID = request.LaboratorioID
            };

            _context.AdminUsers.Add(user);
            await _context.SaveChangesAsync();
            return Ok(new { user.AdminUserID, user.Username, user.NombreCompleto, user.Rol, message = "Usuario creado correctamente." });
        }

        // PUT /api/adminusers/{id} - Editar admin
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateAdminUserRequest request)
        {
            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null) return NotFound(new { message = "Usuario no encontrado." });

            // No se puede editar el superadmin
            if (user.Rol == "superadmin")
                return BadRequest(new { message = "No se puede editar el superadministrador." });

            // Verificar username duplicado si cambió
            if (user.Username != request.Username && await _context.AdminUsers.AnyAsync(u => u.Username == request.Username))
                return Conflict(new { message = "El nombre de usuario ya está en uso." });

            user.Username = request.Username;
            user.NombreCompleto = request.NombreCompleto;
            user.Email = request.Email ?? "";
            user.Activo = request.Activo;
            user.LaboratorioID = request.LaboratorioID;

            if (!string.IsNullOrWhiteSpace(request.NuevaPassword))
                user.PasswordHash = ApplicationDbContext.HashPassword(request.NuevaPassword);

            await _context.SaveChangesAsync();
            return Ok(new { message = "Usuario actualizado correctamente." });
        }

        // DELETE /api/adminusers/{id} - Eliminar admin
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null) return NotFound(new { message = "Usuario no encontrado." });

            if (user.Rol == "superadmin")
                return BadRequest(new { message = "No se puede eliminar el superadministrador." });

            _context.AdminUsers.Remove(user);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Usuario eliminado correctamente." });
        }
    }

    public class CreateAdminUserRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Rol { get; set; }
        public int? LaboratorioID { get; set; }
    }

    public class UpdateAdminUserRequest
    {
        public string Username { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Email { get; set; }
        public bool Activo { get; set; }
        public string? NuevaPassword { get; set; }
        public int? LaboratorioID { get; set; }
    }
}
