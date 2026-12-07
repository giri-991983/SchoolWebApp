using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolWebApp.Models
{
    // A staff role (Teacher, Accountant, Driver...) belongs to one institution
    // (OrganisationID) and one access level (UserRoleID).
    [Table("StaffRoles")]
    public class StaffRoles
    {
        [Key]
        public int StaffRoleID { get; set; }

        // InstitutionID, named OrganisationID in the shared database.
        public int OrganisationID { get; set; }

        [StringLength(100)]
        public string RoleName { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public DateTime CreatedDate { get; set; }

        public int UserRoleID { get; set; }
    }
}
