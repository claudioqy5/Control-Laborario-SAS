using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ControlLaboratorio.API.Models
{
    public class MapaLaboratorio
    {
        [Key]
        public int MapaID { get; set; }

        [Required]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        public int Filas { get; set; } = 5;
        public int Columnas { get; set; } = 8;

        /// <summary>
        /// JSON array de slots: [{ "slot": 0, "tipo": "equipo"|"vacio"|"pasillo" }]
        /// tipo "equipo" = celda que puede tener un equipo asignado
        /// tipo "vacio"  = celda vacía (pasillo, pared, etc.)
        /// </summary>
        [Column(TypeName = "nvarchar(max)")]
        public string LayoutJson { get; set; } = "[]";

        public DateTime CreadoEn { get; set; } = DateTime.Now;

        // Relación con Laboratorio (un mapa puede estar asignado a un laboratorio)
        public int? LaboratorioID { get; set; }

        [ForeignKey("LaboratorioID")]
        public Laboratorio? Laboratorio { get; set; }
    }
}
