using ControlLaboratorio.API.Data;
using ControlLaboratorio.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ControlLaboratorio.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MapasController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        public MapasController(ApplicationDbContext context) { _context = context; }

        // GET /api/mapas — Todos los mapas (superadmin)
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var mapas = await _context.MapasLaboratorio
                .Select(m => new
                {
                    m.MapaID,
                    m.Nombre,
                    m.Filas,
                    m.Columnas,
                    m.LayoutJson,
                    m.CreadoEn,
                    m.LaboratorioID,
                    LaboratorioNombre = _context.Laboratorios
                        .Where(l => l.MapaID == m.MapaID)
                        .Select(l => l.Nombre)
                        .FirstOrDefault()
                })
                .OrderByDescending(m => m.CreadoEn)
                .ToListAsync();
            return Ok(mapas);
        }

        // GET /api/mapas/{id} — Detalle de un mapa
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var mapa = await _context.MapasLaboratorio.FindAsync(id);
            if (mapa == null) return NotFound(new { message = "Mapa no encontrado." });
            return Ok(mapa);
        }

        // GET /api/mapas/by-laboratorio/{labId} — Mapa del laboratorio (para el admin)
        [HttpGet("by-laboratorio/{labId}")]
        public async Task<IActionResult> GetByLaboratorio(int labId)
        {
            var lab = await _context.Laboratorios
                .Include(l => l.Mapa)
                .FirstOrDefaultAsync(l => l.LaboratorioID == labId);

            if (lab == null) return NotFound(new { message = "Laboratorio no encontrado." });
            if (lab.Mapa == null) return Ok(null); // Sin mapa asignado aún

            return Ok(new
            {
                lab.Mapa.MapaID,
                lab.Mapa.Nombre,
                lab.Mapa.Filas,
                lab.Mapa.Columnas,
                lab.Mapa.LayoutJson
            });
        }

        // POST /api/mapas — Crear mapa
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] MapaRequest request)
        {
            if (request.Filas < 1 || request.Filas > 20 || request.Columnas < 1 || request.Columnas > 20)
                return BadRequest(new { message = "Filas y columnas deben estar entre 1 y 20." });

            // Generar layout por defecto (todos los slots son tipo 'equipo' para que el usuario los configure)
            var totalSlots = request.Filas * request.Columnas;
            var slots = Enumerable.Range(0, totalSlots)
                .Select(i => new { slot = i, tipo = request.Layout?.Contains(i) == true ? "equipo" : "vacio" })
                .ToList();

            // Si se envía un layout personalizado usarlo, sino el default
            var layoutJson = request.LayoutJson ?? System.Text.Json.JsonSerializer.Serialize(slots);

            var mapa = new MapaLaboratorio
            {
                Nombre = request.Nombre,
                Filas = request.Filas,
                Columnas = request.Columnas,
                LayoutJson = layoutJson
            };
            _context.MapasLaboratorio.Add(mapa);
            await _context.SaveChangesAsync();
            return Ok(new { mapa.MapaID, mapa.Nombre, message = "Mapa creado correctamente." });
        }

        // PUT /api/mapas/{id} — Actualizar mapa (layout)
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] MapaRequest request)
        {
            var mapa = await _context.MapasLaboratorio.FindAsync(id);
            if (mapa == null) return NotFound(new { message = "Mapa no encontrado." });

            mapa.Nombre = request.Nombre;
            mapa.Filas = request.Filas;
            mapa.Columnas = request.Columnas;
            if (request.LayoutJson != null) mapa.LayoutJson = request.LayoutJson;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Mapa actualizado." });
        }

        // DELETE /api/mapas/{id} — Eliminar mapa
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var mapa = await _context.MapasLaboratorio.FindAsync(id);
            if (mapa == null) return NotFound(new { message = "Mapa no encontrado." });

            // Desvincular laboratorio si lo tiene asignado
            var lab = await _context.Laboratorios.FirstOrDefaultAsync(l => l.MapaID == id);
            if (lab != null) { lab.MapaID = null; }

            _context.MapasLaboratorio.Remove(mapa);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Mapa eliminado." });
        }

        // POST /api/mapas/{mapaId}/assign-laboratorio/{labId} — Asignar mapa a laboratorio
        [HttpPost("{mapaId}/assign-laboratorio/{labId}")]
        public async Task<IActionResult> AssignToLaboratorio(int mapaId, int labId)
        {
            var mapa = await _context.MapasLaboratorio.FindAsync(mapaId);
            if (mapa == null) return NotFound(new { message = "Mapa no encontrado." });

            var lab = await _context.Laboratorios.FindAsync(labId);
            if (lab == null) return NotFound(new { message = "Laboratorio no encontrado." });

            // Quitar mapa anterior del laboratorio si tenía uno
            var labAnterior = await _context.Laboratorios.FirstOrDefaultAsync(l => l.MapaID == mapaId && l.LaboratorioID != labId);
            if (labAnterior != null) labAnterior.MapaID = null;

            lab.MapaID = mapaId;
            await _context.SaveChangesAsync();
            return Ok(new { message = $"Mapa '{mapa.Nombre}' asignado al laboratorio '{lab.Nombre}'." });
        }

        // POST /api/mapas/{mapaId}/unassign — Desasignar mapa de su laboratorio
        [HttpPost("{mapaId}/unassign")]
        public async Task<IActionResult> Unassign(int mapaId)
        {
            var lab = await _context.Laboratorios.FirstOrDefaultAsync(l => l.MapaID == mapaId);
            if (lab != null) { lab.MapaID = null; await _context.SaveChangesAsync(); }
            return Ok(new { message = "Mapa desasignado." });
        }
    }

    public class MapaRequest
    {
        public string Nombre { get; set; } = "Nuevo Mapa";
        public int Filas { get; set; } = 5;
        public int Columnas { get; set; } = 8;
        public string? LayoutJson { get; set; }
        public List<int>? Layout { get; set; } // Slots activos (tipo 'equipo')
    }
}
