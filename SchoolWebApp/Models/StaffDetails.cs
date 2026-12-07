using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolWebApp.Models
{
    // Same table and columns that GRRITSchoolPortal uses (shared GRR_SchoolDB).
    [Table("StaffDetails")]
    public class StaffDetails
    {
        [Key]
        public int StaffID { get; set; }

        [StringLength(50)]
        public string StaffCode { get; set; } = string.Empty;

        public int InstitutionID { get; set; }

        // "Access level" in the UI.
        public int UserRoleID { get; set; }

        public int StaffRoleID { get; set; }

        public int PayrollCampusID { get; set; }

        [StringLength(50)]
        public string? StaffGUID { get; set; }

        [StringLength(50)]
        public string? StaffReferenceCode { get; set; }

        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [StringLength(100)]
        public string MiddleName { get; set; } = string.Empty;

        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        // 1 = Male, 2 = Female, 3 = Other
        public int Gender { get; set; }

        public DateTime? DOB { get; set; }

        [StringLength(10)]
        public string? CountryCode { get; set; }

        [StringLength(50)]
        public string? MobileNo { get; set; }

        [StringLength(200)]
        public string? EmailID { get; set; }

        [StringLength(200)]
        public string? Qualification { get; set; }

        public decimal? NoOfYearsExperience { get; set; }

        public string? Address { get; set; }

        public int CreatedBy { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedDate { get; set; }

        public static string GenderName(int gender) => gender switch
        {
            1 => "Male",
            2 => "Female",
            3 => "Other",
            _ => "Not specified"
        };
    }
}
