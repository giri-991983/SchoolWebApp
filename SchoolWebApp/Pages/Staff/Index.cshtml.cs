using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SchoolWebApp.Data;
using SchoolWebApp.Models;
using SchoolWebApp.Services;

namespace SchoolWebApp.Pages.Staff
{
    // Staff Details: list, add and edit staff of one institution. Creation follows
    // GRRITSchoolPortal's StaffController.AddStaff: the staff code comes from the role's
    // prefix (Staff Code Settings), then a sign-in is created on the SSO server.
    public class IndexModel : PageModel
    {
        private static readonly Regex MobilePattern = new(@"^[0-9\s\-+()]*$", RegexOptions.Compiled);
        private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        private readonly ApplicationDbContext _context;
        private readonly StaffLoginService _staffLogin;

        public IndexModel(ApplicationDbContext context, StaffLoginService staffLogin)
        {
            _context = context;
            _staffLogin = staffLogin;
        }

        public List<UserRoles> AccessLevels { get; private set; } = new();

        [BindProperty]
        public StaffDetails Staff { get; set; } = new();

        public class Row
        {
            public int StaffID { get; set; }
            public string StaffCode { get; set; } = string.Empty;
            public string FullName { get; set; } = string.Empty;
            public int Gender { get; set; }
            public DateTime? DOB { get; set; }
            public string? StaffRole { get; set; }
            public string? AccessLevel { get; set; }
            public string? MobileNo { get; set; }
            public string? EmailID { get; set; }
            public string? PayrollCampus { get; set; }
            public bool IsActive { get; set; }
            public bool HasLogin { get; set; }
        }

        public async Task OnGetAsync()
        {
            AccessLevels = await _context.UserRoles.OrderBy(u => u.RoleName).ToListAsync();
        }

        // Filter: institution (required), access level and staff role (0 = all).
        public async Task<IActionResult> OnGetStaffAsync(int institutionId, int userRoleId, int staffRoleId)
        {
            if (institutionId <= 0)
            {
                return BadRequest("Please select an institution.");
            }

            var rows = await (from s in _context.StaffDetails
                              where s.InstitutionID == institutionId
                                    && (userRoleId == 0 || s.UserRoleID == userRoleId)
                                    && (staffRoleId == 0 || s.StaffRoleID == staffRoleId)
                              join r in _context.StaffRoles on s.StaffRoleID equals r.StaffRoleID into rg
                              from r in rg.DefaultIfEmpty()
                              join u in _context.UserRoles on s.UserRoleID equals u.UserRoleID into ug
                              from u in ug.DefaultIfEmpty()
                              join c in _context.Campuses on s.PayrollCampusID equals c.CampusID into cg
                              from c in cg.DefaultIfEmpty()
                              orderby s.StaffCode
                              select new Row
                              {
                                  StaffID = s.StaffID,
                                  StaffCode = s.StaffCode,
                                  FullName = s.FullName,
                                  Gender = s.Gender,
                                  DOB = s.DOB,
                                  StaffRole = r != null ? r.RoleName : null,
                                  AccessLevel = u != null ? u.RoleName : null,
                                  MobileNo = s.MobileNo,
                                  EmailID = s.EmailID,
                                  PayrollCampus = c != null ? c.CampuseName : null,
                                  IsActive = s.IsActive,
                                  HasLogin = s.StaffGUID != null && s.StaffGUID != ""
                              }).ToListAsync();

            return Partial("_StaffTable", rows);
        }

        // Staff roles for the cascading dropdowns, with whether each has a code prefix.
        public async Task<IActionResult> OnGetStaffRolesAsync(int institutionId, int userRoleId)
        {
            var roles = await _context.StaffRoles
                .Where(r => r.OrganisationID == institutionId && r.UserRoleID == userRoleId && r.IsActive)
                .OrderBy(r => r.RoleName)
                .Select(r => new
                {
                    id = r.StaffRoleID,
                    name = r.RoleName,
                    prefix = _context.StaffCodeSettings
                        .Where(s => s.InstitutionID == institutionId && s.StaffRoleID == r.StaffRoleID)
                        .Select(s => s.StaffCodePrefix)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return new JsonResult(roles);
        }

        public async Task<IActionResult> OnGetCampusesAsync(int institutionId)
        {
            var campuses = await _context.Campuses
                .Where(c => c.InstitutionID == institutionId)
                .OrderBy(c => c.CampuseName)
                .Select(c => new { id = c.CampusID, name = c.CampuseName })
                .ToListAsync();

            return new JsonResult(campuses);
        }

        public async Task<IActionResult> OnGetStaffMemberAsync(int id)
        {
            var s = await _context.StaffDetails.AsNoTracking().FirstOrDefaultAsync(x => x.StaffID == id);
            if (s == null)
            {
                return new JsonResult(new { success = false, message = "Staff member not found." });
            }

            return new JsonResult(new
            {
                success = true,
                staff = new
                {
                    s.StaffID,
                    s.StaffCode,
                    s.InstitutionID,
                    s.UserRoleID,
                    s.StaffRoleID,
                    s.PayrollCampusID,
                    s.StaffReferenceCode,
                    s.FirstName,
                    s.MiddleName,
                    s.LastName,
                    s.Gender,
                    DOB = s.DOB?.ToString("yyyy-MM-dd"),
                    s.MobileNo,
                    s.EmailID,
                    s.Qualification,
                    s.NoOfYearsExperience,
                    s.Address,
                    s.IsActive,
                    HasLogin = !string.IsNullOrEmpty(s.StaffGUID)
                }
            });
        }

        public async Task<IActionResult> OnPostAddStaffAsync()
        {
            var error = await ValidateAsync(Staff);
            if (error != null)
            {
                return new JsonResult(new { success = false, message = error });
            }

            var setting = await _context.StaffCodeSettings.FirstOrDefaultAsync(x =>
                x.InstitutionID == Staff.InstitutionID && x.StaffRoleID == Staff.StaffRoleID);
            if (setting == null || string.IsNullOrWhiteSpace(setting.StaffCodePrefix))
            {
                return new JsonResult(new { success = false, message = "Staff code prefix is not set for this staff role. Set it under Staff Code Settings first." });
            }

            var staff = new StaffDetails
            {
                InstitutionID = Staff.InstitutionID,
                CreatedDate = DateTime.Now,
                IsActive = true,
                CreatedBy = 1
            };
            CopyEditableFields(Staff, staff);

            await using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    staff.StaffCode = await StaffCodeGenerator.NextCodeAsync(_context, staff.InstitutionID, staff.StaffRoleID, setting.StaffCodePrefix);
                    _context.StaffDetails.Add(staff);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return new JsonResult(new { success = false, message = "Could not add the staff member: " + (ex.InnerException?.Message ?? ex.Message) });
                }
            }

            // Sign-in creation happens after the staff record is saved, as in the portal.
            // If it fails the staff member stays saved and the admin can retry from the table.
            var login = await CreateLoginAsync(staff);
            var message = login.Created
                ? $"Staff added with code {staff.StaffCode}. Their sign-in username and first password are {staff.StaffCode}."
                : $"Staff added with code {staff.StaffCode}, but their sign-in was not created: {login.Error} Use \"Create sign-in\" in the table to try again.";

            return new JsonResult(new { success = true, loginCreated = login.Created, staffCode = staff.StaffCode, message });
        }

        public async Task<IActionResult> OnPostEditStaffAsync()
        {
            var staff = await _context.StaffDetails.FirstOrDefaultAsync(s => s.StaffID == Staff.StaffID);
            if (staff == null)
            {
                return new JsonResult(new { success = false, message = "Staff member not found." });
            }

            // Institution and staff code never change on edit.
            Staff.InstitutionID = staff.InstitutionID;
            var error = await ValidateAsync(Staff);
            if (error != null)
            {
                return new JsonResult(new { success = false, message = error });
            }

            try
            {
                CopyEditableFields(Staff, staff);
                staff.IsActive = Staff.IsActive;
                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true, message = "Staff details updated." });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = "Could not update the staff member: " + (ex.InnerException?.Message ?? ex.Message) });
            }
        }

        // Retry for staff whose sign-in was not created when they were added.
        public async Task<IActionResult> OnPostCreateLoginAsync(int staffId)
        {
            var staff = await _context.StaffDetails.FirstOrDefaultAsync(s => s.StaffID == staffId);
            if (staff == null)
            {
                return new JsonResult(new { success = false, message = "Staff member not found." });
            }
            if (!string.IsNullOrEmpty(staff.StaffGUID))
            {
                return new JsonResult(new { success = false, message = "This staff member already has a sign-in." });
            }

            var login = await CreateLoginAsync(staff);
            return login.Created
                ? new JsonResult(new { success = true, message = $"Sign-in created. Username and first password: {staff.StaffCode}." })
                : new JsonResult(new { success = false, message = "Sign-in not created: " + login.Error });
        }

        public async Task<IActionResult> OnGetStaffCampusesAsync(int staffId)
        {
            var staff = await _context.StaffDetails.AsNoTracking().FirstOrDefaultAsync(s => s.StaffID == staffId);
            if (staff == null)
            {
                return new JsonResult(new { success = false, message = "Staff member not found." });
            }

            var assigned = await _context.StaffToCampuses
                .Where(s => s.StaffID == staffId && s.IsAssign)
                .Select(s => s.CampusID)
                .ToListAsync();

            var campuses = await _context.Campuses
                .Where(c => c.InstitutionID == staff.InstitutionID)
                .OrderBy(c => c.CampuseName)
                .Select(c => new { id = c.CampusID, name = c.CampuseName, assigned = assigned.Contains(c.CampusID), payroll = c.CampusID == staff.PayrollCampusID })
                .ToListAsync();

            return new JsonResult(new { success = true, staff = new { staff.StaffID, staff.StaffCode, staff.FullName }, campuses });
        }

        // Same as the portal's ManageCampuses: un-assign everything, then assign the selected campuses.
        public async Task<IActionResult> OnPostSaveCampusesAsync(int staffId, List<int> campusIds)
        {
            try
            {
                var staff = await _context.StaffDetails.FirstOrDefaultAsync(s => s.StaffID == staffId);
                if (staff == null)
                {
                    return new JsonResult(new { success = false, message = "Staff member not found." });
                }
                if (campusIds == null || campusIds.Count == 0)
                {
                    return new JsonResult(new { success = false, message = "Please select at least one campus." });
                }

                var validIds = await _context.Campuses
                    .Where(c => c.InstitutionID == staff.InstitutionID && campusIds.Contains(c.CampusID))
                    .Select(c => c.CampusID)
                    .ToListAsync();

                var existing = await _context.StaffToCampuses.Where(s => s.StaffID == staffId).ToListAsync();
                foreach (var row in existing)
                {
                    bool assign = validIds.Contains(row.CampusID);
                    if (row.IsAssign != assign)
                    {
                        row.IsAssign = assign;
                        row.CreatedDate = DateTime.Now;
                    }
                }
                foreach (var campusId in validIds.Where(id => existing.All(e => e.CampusID != id)))
                {
                    _context.StaffToCampuses.Add(new StaffToCampus
                    {
                        StaffID = staffId,
                        InstitutionID = staff.InstitutionID,
                        CampusID = campusId,
                        IsAssign = true,
                        CreatedDate = DateTime.Now
                    });
                }

                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true, message = "Campuses updated." });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = "Could not save campuses: " + ex.Message });
            }
        }

        private async Task<StaffLoginService.Result> CreateLoginAsync(StaffDetails staff)
        {
            var accessLevel = await _context.UserRoles
                .Where(u => u.UserRoleID == staff.UserRoleID)
                .Select(u => u.RoleName)
                .FirstOrDefaultAsync() ?? string.Empty;

            var login = await _staffLogin.RegisterAsync(staff.StaffCode, staff.EmailID, accessLevel, staff.InstitutionID, staff.StaffID, staff.FullName);
            if (login.Created && !string.IsNullOrEmpty(login.UserId))
            {
                staff.StaffGUID = login.UserId.ToUpperInvariant();
                await _context.SaveChangesAsync();
            }
            return login;
        }

        private static void CopyEditableFields(StaffDetails from, StaffDetails to)
        {
            to.UserRoleID = from.UserRoleID;
            to.StaffRoleID = from.StaffRoleID;
            to.PayrollCampusID = from.PayrollCampusID;
            to.StaffReferenceCode = Clean(from.StaffReferenceCode);
            to.FirstName = from.FirstName.Trim();
            to.MiddleName = from.MiddleName?.Trim() ?? string.Empty;
            to.LastName = from.LastName.Trim();
            to.FullName = string.Join(" ", new[] { to.FirstName, to.MiddleName, to.LastName }.Where(n => !string.IsNullOrWhiteSpace(n)));
            to.Gender = from.Gender;
            to.DOB = from.DOB;
            to.MobileNo = Clean(from.MobileNo);
            to.EmailID = Clean(from.EmailID);
            to.Qualification = Clean(from.Qualification);
            to.NoOfYearsExperience = from.NoOfYearsExperience;
            to.Address = Clean(from.Address);
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        // Server-side copy of the form rules, so a bad request can't save half a record.
        private async Task<string?> ValidateAsync(StaffDetails s)
        {
            if (s.InstitutionID <= 0 || !await _context.Institutions.AnyAsync(i => i.InstitutionID == s.InstitutionID))
                return "Please select an institution.";
            if (s.UserRoleID <= 0 || !await _context.UserRoles.AnyAsync(u => u.UserRoleID == s.UserRoleID))
                return "Please select an access level.";
            if (s.StaffRoleID <= 0 || !await _context.StaffRoles.AnyAsync(r => r.StaffRoleID == s.StaffRoleID && r.OrganisationID == s.InstitutionID && r.UserRoleID == s.UserRoleID))
                return "Please select a staff role for this institution and access level.";
            if (s.PayrollCampusID <= 0 || !await _context.Campuses.AnyAsync(c => c.CampusID == s.PayrollCampusID && c.InstitutionID == s.InstitutionID))
                return "Please select a payroll campus of this institution.";
            if (string.IsNullOrWhiteSpace(s.FirstName) || s.FirstName.Trim().Length > 100)
                return "Please enter a first name (up to 100 characters).";
            if (string.IsNullOrWhiteSpace(s.LastName) || s.LastName.Trim().Length > 100)
                return "Please enter a last name (up to 100 characters).";
            if ((s.MiddleName?.Trim().Length ?? 0) > 100)
                return "Middle name must not exceed 100 characters.";
            if (s.Gender is < 1 or > 3)
                return "Please select a gender.";
            if (s.DOB == null || s.DOB > DateTime.Today || s.DOB < new DateTime(1900, 1, 1))
                return "Please enter a valid date of birth.";
            if (string.IsNullOrWhiteSpace(s.EmailID) || s.EmailID.Trim().Length > 200 || !EmailPattern.IsMatch(s.EmailID.Trim()))
                return "Please enter a valid email address.";
            if (!string.IsNullOrEmpty(s.MobileNo) && (s.MobileNo.Length > 50 || !MobilePattern.IsMatch(s.MobileNo)))
                return "Please enter a valid mobile number.";
            if ((s.StaffReferenceCode?.Length ?? 0) > 50)
                return "Staff reference code must not exceed 50 characters.";
            if ((s.Qualification?.Length ?? 0) > 200)
                return "Qualification must not exceed 200 characters.";
            if (s.NoOfYearsExperience < 0 || s.NoOfYearsExperience > 80)
                return "Experience must be between 0 and 80 years.";
            return null;
        }
    }
}
