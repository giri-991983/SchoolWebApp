using Microsoft.EntityFrameworkCore;
using SchoolWebApp.Models;

namespace SchoolWebApp.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }
        public DbSet<Institution> Institutions { get; set; }
        public DbSet<Zone> Zones { get; set; }
        public DbSet<CampusType> CampusTypes { get; set; }
        public DbSet<Campus> Campuses { get; set; }
        public DbSet<Country> Countries { get; set; }
        public DbSet<State> States { get; set; }
        public DbSet<City> Cities { get; set; }
        public DbSet<CampusBoardingType> CampusBoardingTypes { get; set; }
        public DbSet<BoardingTypes> BoardingTypes { get; set; }
        public DbSet<Board> Boards { get; set; }
        public DbSet<ClassStage> ClassStages { get; set; }
        public DbSet<MasterClass> MasterClasses { get; set; }
        public DbSet<Class> Classes { get; set; }
        public DbSet<ClassRoom> ClassRooms { get; set; }
        public DbSet<CourseBatch> CourseBatches { get; set; }
        public DbSet<AcademicYears> AcademicYears { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<CourseYear> CourseYears { get; set; }
        public DbSet<MasterCourse> MasterCourses { get; set; }
        public DbSet<FeePaymentModes> FeePaymentModes { get; set; }

        // Staff management (tables shared with GRRITSchoolPortal)
        public DbSet<UserRoles> UserRoles { get; set; }
        public DbSet<StaffRoles> StaffRoles { get; set; }
        public DbSet<StaffCodeSetting> StaffCodeSettings { get; set; }
        public DbSet<StaffDetails> StaffDetails { get; set; }
        public DbSet<StaffToCampus> StaffToCampuses { get; set; }

        // Modules and menus (tables shared with GRRITSchoolPortal)
        public DbSet<Module> Modules { get; set; }
        public DbSet<WebMenu> WebMenus { get; set; }
        public DbSet<WebMenuToUserRole> WebMenusToUserRoles { get; set; }


    }
}
