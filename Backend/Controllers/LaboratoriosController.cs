using ControlLaboratorio.API.Data;
using ControlLaboratorio.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ControlLaboratorio.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LaboratoriosController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        public LaboratoriosController(ApplicationDbContext context) { _context = context; }

        // GET /api/laboratorios - Lista todos los laboratorios
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var labs = await _context.Laboratorios
                .Select(l => new
                {
                    l.LaboratorioID,
                    l.Nombre,
                    l.Descripcion,
                    l.Activo,
                    l.CreadoEn,
                    TotalEquipos = _context.Equipos.Count(e => e.LaboratorioID == l.LaboratorioID),
                    TotalAlumnos = _context.Alumnos.Count(a => a.LaboratorioID == l.LaboratorioID),
                    TotalAdmins = _context.AdminUsers.Count(a => a.LaboratorioID == l.LaboratorioID)
                })
                .OrderBy(l => l.Nombre)
                .ToListAsync();
            return Ok(labs);
        }

        // POST /api/laboratorios - Crear laboratorio
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] LaboratorioRequest request)
        {
            var lab = new Laboratorio
            {
                Nombre = request.Nombre,
                Descripcion = request.Descripcion ?? "",
                Activo = true
            };
            _context.Laboratorios.Add(lab);
            await _context.SaveChangesAsync();
            return Ok(new { lab.LaboratorioID, lab.Nombre, message = "Laboratorio creado." });
        }

        // PUT /api/laboratorios/{id} - Editar laboratorio
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] LaboratorioRequest request)
        {
            var lab = await _context.Laboratorios.FindAsync(id);
            if (lab == null) return NotFound(new { message = "Laboratorio no encontrado." });
            lab.Nombre = request.Nombre;
            lab.Descripcion = request.Descripcion ?? "";
            lab.Activo = request.Activo;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Laboratorio actualizado." });
        }

        // DELETE /api/laboratorios/{id} - Eliminar laboratorio
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var lab = await _context.Laboratorios.FindAsync(id);
            if (lab == null) return NotFound(new { message = "Laboratorio no encontrado." });

            // Desvincular equipos y alumnos antes de eliminar
            var equipos = await _context.Equipos.Where(e => e.LaboratorioID == id).ToListAsync();
            equipos.ForEach(e => e.LaboratorioID = null);
            var alumnos = await _context.Alumnos.Where(a => a.LaboratorioID == id).ToListAsync();
            alumnos.ForEach(a => a.LaboratorioID = null);
            var admins = await _context.AdminUsers.Where(a => a.LaboratorioID == id).ToListAsync();
            admins.ForEach(a => a.LaboratorioID = null);

            _context.Laboratorios.Remove(lab);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Laboratorio eliminado y equipos desvinculados." });
        }

        // POST /api/laboratorios/{id}/assign-equipo - Asignar equipo al laboratorio
        [HttpPost("{id}/assign-equipo")]
        public async Task<IActionResult> AssignEquipo(int id, [FromBody] AssignEquipoRequest request)
        {
            var lab = await _context.Laboratorios.FindAsync(id);
            if (lab == null) return NotFound(new { message = "Laboratorio no encontrado." });

            var equipo = await _context.Equipos.FindAsync(request.EquipoID);
            if (equipo == null) return NotFound(new { message = "Equipo no encontrado." });

            equipo.LaboratorioID = id;
            await _context.SaveChangesAsync();
            return Ok(new { message = $"Equipo '{equipo.NombreRed}' asignado al laboratorio '{lab.Nombre}'." });
        }

        // POST /api/laboratorios/{id}/remove-equipo - Quitar equipo del laboratorio
        [HttpPost("{id}/remove-equipo")]
        public async Task<IActionResult> RemoveEquipo(int id, [FromBody] AssignEquipoRequest request)
        {
            var equipo = await _context.Equipos.FindAsync(request.EquipoID);
            if (equipo == null) return NotFound(new { message = "Equipo no encontrado." });
            equipo.LaboratorioID = null;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Equipo desvinculado del laboratorio." });
        }

        // GET /api/laboratorios/equipos-sin-asignar - Equipos sin laboratorio
        [HttpGet("equipos-sin-asignar")]
        public async Task<IActionResult> GetEquiposSinAsignar()
        {
            var equipos = await _context.Equipos
                .Where(e => e.LaboratorioID == null)
                .Select(e => new { e.EquipoID, e.NombreRed, e.Ubicacion, e.Estado })
                .ToListAsync();
            return Ok(equipos);
        }

        // GET /api/laboratorios/{id}/equipos - Equipos de un laboratorio
        [HttpGet("{id}/equipos")]
        public async Task<IActionResult> GetEquipos(int id)
        {
            var equipos = await _context.Equipos
                .Where(e => e.LaboratorioID == id)
                .Select(e => new { e.EquipoID, e.NombreRed, e.Ubicacion, e.Estado, e.PosicionMapa })
                .ToListAsync();
            return Ok(equipos);
        }
    }

    public class LaboratorioRequest
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool Activo { get; set; } = true;
    }

    public class AssignEquipoRequest
    {
        public int EquipoID { get; set; }
    }
}
