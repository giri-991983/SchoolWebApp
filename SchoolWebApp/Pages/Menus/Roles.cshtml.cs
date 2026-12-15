using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SchoolWebApp.Data;
using SchoolWebApp.Models;

namespace SchoolWebApp.Pages.Menus
{
    // Menu access: which access levels (UserRoles) can see which web menus (WebMenusToUserRoles).
    public class RolesModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public RolesModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public List<UserRoles> AccessLevels { get; private set; } = new();
        public List<Module> Modules { get; private set; } = new();

        public class Row
        {
            public int WebMenusToUserRoleID { get; set; }
            public string AccessLevel { get; set; } = string.Empty;
            public string ModuleName { get; set; } = string.Empty;
            public string? GroupName { get; set; }
            public string? PageTitle { get; set; }
            public string? PageUrl { get; set; }
            public bool IsActive { get; set; }
        }

        public async Task OnGetAsync()
        {
            AccessLevels = await _context.UserRoles.OrderBy(u => u.RoleName).ToListAsync();
            Modules = await _context.Modules.OrderBy(m => m.SNo).ThenBy(m => m.ModuleName).ToListAsync();
        }

        // 0 in either filter means all.
        public async Task<IActionResult> OnGetAssignmentsAsync(int userRoleId, int moduleId)
        {
            var rows = await (from a in _context.WebMenusToUserRoles
                              where userRoleId == 0 || a.UserRoleID == userRoleId
                              join w in _context.WebMenus on a.WebMenuID equals w.WebMenuID
                              where moduleId == 0 || w.ModuleID == moduleId
                              join u in _context.UserRoles on a.UserRoleID equals u.UserRoleID into ug
                              from u in ug.DefaultIfEmpty()
                              join m in _context.Modules on w.ModuleID equals m.ModuleID into mg
                              from m in mg.DefaultIfEmpty()
                              orderby u.RoleName, m.SNo, w.GroupName, w.SNo
                              select new Row
                              {
                                  WebMenusToUserRoleID = a.WebMenusToUserRoleID,
                                  AccessLevel = u != null ? u.RoleName : "",
                                  ModuleName = m != null ? (m.ModuleName ?? "") : "",
                                  GroupName = w.GroupName,
                                  PageTitle = w.PageTitle,
                                  PageUrl = w.PageUrl,
                                  IsActive = w.IsActive == true
                              }).ToListAsync();

            return Partial("_RolesTable", rows);
        }

        // Menus of a module (or all) that the access level can't see yet, for the add form.
        public async Task<IActionResult> OnGetAvailableMenusAsync(int userRoleId, int moduleId)
        {
            var assigned = _context.WebMenusToUserRoles.Where(a => a.UserRoleID == userRoleId).Select(a => a.WebMenuID);
            var menus = await (from w in _context.WebMenus
                               where (moduleId == 0 || w.ModuleID == moduleId) && !assigned.Contains(w.WebMenuID)
                               join m in _context.Modules on w.ModuleID equals m.ModuleID into mg
                               from m in mg.DefaultIfEmpty()
                               orderby m.SNo, w.GroupName, w.SNo
                               select new
                               {
                                   w.WebMenuID,
                                   w.PageTitle,
                                   w.GroupName,
                                   ModuleName = m != null ? m.ModuleName : null,
                                   IsActive = w.IsActive == true
                               }).ToListAsync();

            return new JsonResult(new { success = true, menus });
        }

        // Give one access level several menus at once.
        public async Task<IActionResult> OnPostSaveAsync(int userRoleId, List<int> webMenuIds)
        {
            try
            {
                if (userRoleId <= 0 || !await _context.UserRoles.AnyAsync(u => u.UserRoleID == userRoleId))
                {
                    return new JsonResult(new { success = false, message = "Please select an access level." });
                }
                webMenuIds = webMenuIds.Where(id => id > 0).Distinct().ToList();
                if (webMenuIds.Count == 0)
                {
                    return new JsonResult(new { success = false, message = "Please select at least one menu." });
                }

                var valid = await _context.WebMenus.Where(w => webMenuIds.Contains(w.WebMenuID)).Select(w => w.WebMenuID).ToListAsync();
                var already = await _context.WebMenusToUserRoles
                    .Where(a => a.UserRoleID == userRoleId && webMenuIds.Contains(a.WebMenuID))
                    .Select(a => a.WebMenuID)
                    .ToListAsync();
                var toAdd = valid.Except(already).ToList();
                if (toAdd.Count == 0)
                {
                    return new JsonResult(new { success = false, message = "This access level already has the selected menus." });
                }

                _context.WebMenusToUserRoles.AddRange(toAdd.Select(id => new WebMenuToUserRole { UserRoleID = userRoleId, WebMenuID = id }));
                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true, message = toAdd.Count == 1 ? "1 menu assigned." : $"{toAdd.Count} menus assigned." });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = "Could not save: " + (ex.InnerException?.Message ?? ex.Message) });
            }
        }

        public async Task<IActionResult> OnPostRemoveAsync(int id)
        {
            var assignment = await _context.WebMenusToUserRoles.FindAsync(id);
            if (assignment == null)
            {
                return new JsonResult(new { success = false, message = "Assignment not found." });
            }
            _context.WebMenusToUserRoles.Remove(assignment);
            await _context.SaveChangesAsync();
            return new JsonResult(new { success = true, message = "Menu access removed." });
        }
    }
}
