using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolWebApp.Models
{
    // Access levels (Admin, Teacher, ...). Shared with GRRITSchoolPortal and its sign-in.
    [Table("UserRoles")]
    public class UserRoles
    {
        [Key]
        public int UserRoleID { get; set; }

        [StringLength(100)]
        public string RoleName { get; set; } = string.Empty;
    }
}
