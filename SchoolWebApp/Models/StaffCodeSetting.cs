using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolWebApp.Models
{
    // Prefix used to generate staff codes for one staff role in one institution,
    // e.g. prefix "TS" gives TS0001, TS0002...
    [Table("StaffCodeSettings")]
    public class StaffCodeSetting
    {
        [Key]
        public int StaffCodeSettingID { get; set; }

        public int InstitutionID { get; set; }

        public int StaffRoleID { get; set; }

        [StringLength(10)]
        public string StaffCodePrefix { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; }
    }
}
