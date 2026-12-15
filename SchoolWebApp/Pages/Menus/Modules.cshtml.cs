using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SchoolWebApp.Data;
using SchoolWebApp.Models;

namespace SchoolWebApp.Pages.Menus
{
    // Manage Modules: the app modules (Setup, Student Management...) that group web menus.
    public class ModulesModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public ModulesModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public class Row
        {
            public Module Module { get; set; } = new();
            public int MenuCount { get; set; }
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnGetModulesAsync()
        {
            var rows = await _context.Modules
                .OrderBy(m => m.SNo).ThenBy(m => m.ModuleName)
                .Select(m => new Row
                {
                    Module = m,
                    MenuCount = _context.WebMenus.Count(w => w.ModuleID == m.ModuleID)
                })
                .ToListAsync();

            return Partial("_ModulesTable", rows);
        }

        public async Task<IActionResult> OnGetModuleAsync(int id)
        {
            var module = await _context.Modules.FindAsync(id);
            if (module == null)
            {
                return new JsonResult(new { success = false, message = "Module not found." });
            }
            return new JsonResult(new { success = true, module });
        }

        // Add (ModuleID = 0) or edit. Module names are unique.
        public async Task<IActionResult> OnPostSaveAsync(Module input)
        {
            try
            {
                input.ModuleName = input.ModuleName?.Trim();
                input.AppKey = input.AppKey?.Trim();
                if (string.IsNullOrEmpty(input.ModuleName) || input.ModuleName.Length > 100)
                {
                    return new JsonResult(new { success = false, message = "Please enter a module name (up to 100 characters)." });
                }
                if (string.IsNullOrEmpty(input.AppKey))
                {
                    return new JsonResult(new { success = false, message = "Please enter an app key." });
                }

                var lowered = input.ModuleName.ToLower();
                bool duplicate = await _context.Modules.AnyAsync(m =>
                    m.ModuleID != input.ModuleID && m.ModuleName != null && m.ModuleName.ToLower().Trim() == lowered);
                if (duplicate)
                {
                    return new JsonResult(new { success = false, message = "A module with this name already exists." });
                }

                Module target;
                if (input.ModuleID == 0)
                {
                    target = new Module();
                    _context.Modules.Add(target);
                }
                else
                {
                    var existing = await _context.Modules.FindAsync(input.ModuleID);
                    if (existing == null)
                    {
                        return new JsonResult(new { success = false, message = "Module not found." });
                    }
                    target = existing;
                }

                target.ModuleName = input.ModuleName;
                target.DisplayName = Clean(input.DisplayName);
                target.Description = Clean(input.Description);
                target.IconUrl = Clean(input.IconUrl);
                target.HomeUrl = Clean(input.HomeUrl);
                target.AppKey = input.AppKey;
                target.Scope = Clean(input.Scope);
                target.SNo = input.SNo ?? ((await _context.Modules.MaxAsync(m => m.SNo)) ?? 0) + 1;

                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true, message = input.ModuleID == 0 ? "Module added." : "Module updated." });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = "Could not save the module: " + (ex.InnerException?.Message ?? ex.Message) });
            }
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
