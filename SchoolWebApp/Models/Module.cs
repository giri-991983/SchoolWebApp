using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolWebApp.Models
{
    // An app module (Setup, Student Management...) that groups web menus.
    // Shared with GRRITSchoolPortal.
    [Table("Modules")]
    public class Module
    {
        [Key]
        public int ModuleID { get; set; }

        public string? ModuleName { get; set; }
        public string? DisplayName { get; set; }
        public string? Description { get; set; }
        public string? IconUrl { get; set; }
        public string? HomeUrl { get; set; }
        public string? AppKey { get; set; }
        public int? SNo { get; set; }
        public string? Scope { get; set; }
    }
}
