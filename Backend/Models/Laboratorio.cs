using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ControlLaboratorio.API.Models
{
    public class Laboratorio
    {
        [Key]
        public int LaboratorioID { get; set; }

        [Required]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(255)]
        public string Descripcion { get; set; } = string.Empty;

        public bool Activo { get; set; } = true;

        public DateTime CreadoEn { get; set; } = DateTime.Now;

        // Mapa asignado a este laboratorio (puede ser null si aún no tiene mapa)
        public int? MapaID { get; set; }

        [ForeignKey("MapaID")]
        public MapaLaboratorio? Mapa { get; set; }

        // Relaciones
        public ICollection<AdminUser> Admins { get; set; } = new List<AdminUser>();
        public ICollection<Equipo> Equipos { get; set; } = new List<Equipo>();
        public ICollection<Alumno> Alumnos { get; set; } = new List<Alumno>();
    }
}
