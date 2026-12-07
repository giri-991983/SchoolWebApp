using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolWebApp.Models
{
    // Campuses a staff member works at (besides the payroll campus).
    [Table("StaffToCampuses")]
    public class StaffToCampus
    {
        [Key]
        public int StaffToCampusID { get; set; }

        public int StaffID { get; set; }

        public int InstitutionID { get; set; }

        public int CampusID { get; set; }

        public bool IsAssign { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}
