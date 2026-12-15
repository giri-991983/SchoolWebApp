using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SchoolWebApp.Data;
using SchoolWebApp.Models;

namespace SchoolWebApp.Pages.Menus
{
    // Manage Web Menus: the menu pages inside each module.
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public IndexModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public List<Module> Modules { get; private set; } = new();
        public List<string> GroupNames { get; private set; } = new();

        [BindProperty(SupportsGet = true)]
        public int ModuleId { get; set; }

        public class Row
        {
            public WebMenu Menu { get; set; } = new();
            public string ModuleName { get; set; } = string.Empty;
            public int RoleCount { get; set; }
        }

        public async Task OnGetAsync()
        {
            Modules = await _context.Modules.OrderBy(m => m.SNo).ThenBy(m => m.ModuleName).ToListAsync();
            GroupNames = await _context.WebMenus
                .Where(w => w.GroupName != null && w.GroupName != "")
                .Select(w => w.GroupName!)
                .Distinct()
                .OrderBy(g => g)
                .ToListAsync();
        }

        // moduleId = 0 lists the menus of every module.
        public async Task<IActionResult> OnGetMenusAsync(int moduleId)
        {
            var rows = await (from w in _context.WebMenus
                              where moduleId == 0 || w.ModuleID == moduleId
                              join m in _context.Modules on w.ModuleID equals m.ModuleID into mg
                              from m in mg.DefaultIfEmpty()
                              orderby m.SNo, w.GroupName, w.SNo
                              select new Row
                              {
                                  Menu = w,
                                  ModuleName = m != null ? (m.ModuleName ?? "") : "",
                                  RoleCount = _context.WebMenusToUserRoles.Count(r => r.WebMenuID == w.WebMenuID)
                              }).ToListAsync();

            return Partial("_MenusTable", rows);
        }

        public async Task<IActionResult> OnGetMenuAsync(int id)
        {
            var menu = await _context.WebMenus.FindAsync(id);
            if (menu == null)
            {
                return new JsonResult(new { success = false, message = "Menu not found." });
            }
            return new JsonResult(new { success = true, menu });
        }

        // Add (WebMenuID = 0) or edit. Page titles are unique within a module.
        public async Task<IActionResult> OnPostSaveAsync(WebMenu input, bool isActive = true)
        {
            try
            {
                input.PageTitle = input.PageTitle?.Trim();
                input.PageUrl = input.PageUrl?.Trim();
                if (input.ModuleID is null or <= 0 || !await _context.Modules.AnyAsync(m => m.ModuleID == input.ModuleID))
                {
                    return new JsonResult(new { success = false, message = "Please select a module." });
                }
                if (string.IsNullOrEmpty(input.PageTitle) || input.PageTitle.Length > 100)
                {
                    return new JsonResult(new { success = false, message = "Please enter a page title (up to 100 characters)." });
                }
                if (string.IsNullOrEmpty(input.PageUrl))
                {
                    return new JsonResult(new { success = false, message = "Please enter a page URL." });
                }

                var lowered = input.PageTitle.ToLower();
                bool duplicate = await _context.WebMenus.AnyAsync(w =>
                    w.ModuleID == input.ModuleID &&
                    w.WebMenuID != input.WebMenuID &&
                    w.PageTitle != null && w.PageTitle.ToLower().Trim() == lowered);
                if (duplicate)
                {
                    return new JsonResult(new { success = false, message = "A menu with this page title already exists in this module." });
                }

                WebMenu target;
                if (input.WebMenuID == 0)
                {
                    target = new WebMenu { CreatedDate = DateTime.Now, IsActive = true };
                    _context.WebMenus.Add(target);
                }
                else
                {
                    var existing = await _context.WebMenus.FindAsync(input.WebMenuID);
                    if (existing == null)
                    {
                        return new JsonResult(new { success = false, message = "Menu not found." });
                    }
                    target = existing;
                    target.IsActive = isActive;
                }

                target.ModuleID = input.ModuleID;
                target.GroupName = Clean(input.GroupName);
                target.PageTitle = input.PageTitle;
                target.PageUrl = input.PageUrl;
                target.IconUrl = Clean(input.IconUrl);
                target.ImageUrl = Clean(input.ImageUrl);
                target.PageDescription = Clean(input.PageDescription);
                target.PageKeywords = Clean(input.PageKeywords);
                target.Controller = Clean(input.Controller);
                target.Action = Clean(input.Action);
                target.SNo = input.SNo ?? ((await _context.WebMenus
                    .Where(w => w.ModuleID == input.ModuleID && w.GroupName == target.GroupName)
                    .MaxAsync(w => w.SNo)) ?? 0) + 1;

                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true, message = input.WebMenuID == 0 ? "Menu added." : "Menu updated." });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = "Could not save the menu: " + (ex.InnerException?.Message ?? ex.Message) });
            }
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
