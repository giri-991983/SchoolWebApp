using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolWebApp.Models
{
    // Which access levels (UserRoles) can see a web menu.
    [Table("WebMenusToUserRoles")]
    public class WebMenuToUserRole
    {
        // The key column is named WebMenusToUserRole (no "ID") in the shared database.
        [Key]
        [Column("WebMenusToUserRole")]
        public int WebMenusToUserRoleID { get; set; }

        public int WebMenuID { get; set; }
        public int UserRoleID { get; set; }
    }
}
