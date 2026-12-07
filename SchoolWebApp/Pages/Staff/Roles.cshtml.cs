using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SchoolWebApp.Data;
using SchoolWebApp.Models;

namespace SchoolWebApp.Pages.Staff
{
    // Manage Staff Roles: roles such as Teacher or Accountant, per institution and access level.
    public class RolesModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public RolesModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public List<UserRoles> AccessLevels { get; private set; } = new();

        public class Row
        {
            public int StaffRoleID { get; set; }
            public string RoleName { get; set; } = string.Empty;
            public int UserRoleID { get; set; }
            public string AccessLevel { get; set; } = string.Empty;
            public bool IsActive { get; set; }
            public string? Prefix { get; set; }
            public int StaffCount { get; set; }
        }

        public async Task OnGetAsync()
        {
            AccessLevels = await _context.UserRoles.OrderBy(u => u.RoleName).ToListAsync();
        }

        // userRoleId = 0 lists roles of every access level.
        public async Task<IActionResult> OnGetRolesAsync(int institutionId, int userRoleId)
        {
            if (institutionId <= 0)
            {
                return BadRequest("Please select an institution.");
            }

            var rows = await (from r in _context.StaffRoles
                              where r.OrganisationID == institutionId && (userRoleId == 0 || r.UserRoleID == userRoleId)
                              join u in _context.UserRoles on r.UserRoleID equals u.UserRoleID into ug
                              from u in ug.DefaultIfEmpty()
                              orderby r.RoleName
                              select new Row
                              {
                                  StaffRoleID = r.StaffRoleID,
                                  RoleName = r.RoleName,
                                  UserRoleID = r.UserRoleID,
                                  AccessLevel = u != null ? u.RoleName : "",
                                  IsActive = r.IsActive,
                                  Prefix = _context.StaffCodeSettings
                                      .Where(s => s.InstitutionID == institutionId && s.StaffRoleID == r.StaffRoleID)
                                      .Select(s => s.StaffCodePrefix)
                                      .FirstOrDefault(),
                                  StaffCount = _context.StaffDetails.Count(s => s.InstitutionID == institutionId && s.StaffRoleID == r.StaffRoleID)
                              }).ToListAsync();

            return Partial("_RolesTable", rows);
        }

        public async Task<IActionResult> OnGetRoleAsync(int id)
        {
            var role = await _context.StaffRoles.FindAsync(id);
            if (role == null)
            {
                return new JsonResult(new { success = false, message = "Staff role not found." });
            }

            return new JsonResult(new
            {
                success = true,
                role = new { role.StaffRoleID, role.RoleName, role.UserRoleID, role.IsActive, role.OrganisationID }
            });
        }

        // Add (staffRoleId = 0) or edit. Role names are unique within an institution,
        // as in GRRITSchoolPortal.
        public async Task<IActionResult> OnPostSaveAsync(int staffRoleId, int institutionId, int userRoleId, string? roleName, bool isActive = true)
        {
            try
            {
                roleName = roleName?.Trim();
                if (institutionId <= 0)
                {
                    return new JsonResult(new { success = false, message = "Please select an institution." });
                }
                if (userRoleId <= 0 || !await _context.UserRoles.AnyAsync(u => u.UserRoleID == userRoleId))
                {
                    return new JsonResult(new { success = false, message = "Please select an access level." });
                }
                if (string.IsNullOrEmpty(roleName) || roleName.Length > 100)
                {
                    return new JsonResult(new { success = false, message = "Please enter a role name (up to 100 characters)." });
                }

                var lowered = roleName.ToLower();
                bool duplicate = await _context.StaffRoles.AnyAsync(r =>
                    r.OrganisationID == institutionId &&
                    r.StaffRoleID != staffRoleId &&
                    r.RoleName.ToLower().Trim() == lowered);
                if (duplicate)
                {
                    return new JsonResult(new { success = false, message = "A staff role with this name already exists for this institution." });
                }

                if (staffRoleId == 0)
                {
                    _context.StaffRoles.Add(new StaffRoles
                    {
                        OrganisationID = institutionId,
                        UserRoleID = userRoleId,
                        RoleName = roleName,
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    });
                    await _context.SaveChangesAsync();
                    return new JsonResult(new { success = true, message = "Staff role added." });
                }

                var existing = await _context.StaffRoles.FirstOrDefaultAsync(r => r.StaffRoleID == staffRoleId && r.OrganisationID == institutionId);
                if (existing == null)
                {
                    return new JsonResult(new { success = false, message = "Staff role not found." });
                }

                existing.RoleName = roleName;
                existing.UserRoleID = userRoleId;
                existing.IsActive = isActive;
                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true, message = "Staff role updated." });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = "Could not save the staff role: " + ex.Message });
            }
        }
    }
}
