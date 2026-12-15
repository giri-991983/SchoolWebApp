using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolWebApp.Models
{
    // A menu page inside a module. Shared with GRRITSchoolPortal, which builds its sidebar from it.
    [Table("WebMenus")]
    public class WebMenu
    {
        [Key]
        public int WebMenuID { get; set; }

        public int? ModuleID { get; set; }
        public string? GroupName { get; set; }
        public string? PageTitle { get; set; }
        public string? PageUrl { get; set; }
        public string? IconUrl { get; set; }
        public string? ImageUrl { get; set; }
        public string? PageDescription { get; set; }
        public string? PageKeywords { get; set; }
        public bool? IsActive { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? Controller { get; set; }
        public string? Action { get; set; }
        public int? SNo { get; set; }
    }
}
