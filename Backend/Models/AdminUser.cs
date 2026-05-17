using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ControlLaboratorio.API.Models
{
    public class AdminUser
    {
        [Key]
        public int AdminUserID { get; set; }

        [Required]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string NombreCompleto { get; set; } = string.Empty;

        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// "superadmin" = desarrollador con acceso total
        /// "admin" = administrador del laboratorio (acceso normal)
        /// </summary>
        [Required]
        [StringLength(20)]
        public string Rol { get; set; } = "admin";

        public bool Activo { get; set; } = true;

        public DateTime CreadoEn { get; set; } = DateTime.Now;

        // Relación con Laboratorio (null = superadmin sin laboratorio fijo)
        public int? LaboratorioID { get; set; }

        [ForeignKey("LaboratorioID")]
        public Laboratorio? Laboratorio { get; set; }
    }
}

