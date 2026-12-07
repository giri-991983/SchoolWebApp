using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SchoolWebApp.Data;
using SchoolWebApp.Models;
using SchoolWebApp.Services;

namespace SchoolWebApp.Pages.Staff
{
    // Staff Code Settings: one code prefix per staff role, per institution.
    // New staff get <prefix><4-digit running number>, e.g. TS0001.
    public class CodeSettingsModel : PageModel
    {
        private static readonly Regex PrefixPattern = new("^[A-Z0-9]{1,10}$", RegexOptions.Compiled);
        private readonly ApplicationDbContext _context;

        public CodeSettingsModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public class Row
        {
            public int StaffRoleID { get; set; }
            public string RoleName { get; set; } = string.Empty;
            public string AccessLevel { get; set; } = string.Empty;
            public string? Prefix { get; set; }
            public int StaffCount { get; set; }
            public string? NextCode { get; set; }
        }

        public void OnGet()
        {
        }

        // Table of every staff role in the institution with its current prefix.
        public async Task<IActionResult> OnGetSettingsAsync(int institutionId)
        {
            if (institutionId <= 0)
            {
                return BadRequest("Please select an institution.");
            }

            var roles = await (from r in _context.StaffRoles
                               where r.OrganisationID == institutionId
                               join u in _context.UserRoles on r.UserRoleID equals u.UserRoleID into ug
                               from u in ug.DefaultIfEmpty()
                               orderby r.RoleName
                               select new Row
                               {
                                   StaffRoleID = r.StaffRoleID,
                                   RoleName = r.RoleName,
                                   AccessLevel = u != null ? u.RoleName : ""
                               }).ToListAsync();

            var prefixes = await _context.StaffCodeSettings
                .Where(s => s.InstitutionID == institutionId)
                .ToDictionaryAsync(s => s.StaffRoleID, s => s.StaffCodePrefix);

            var codesByRole = await _context.StaffDetails
                .Where(s => s.InstitutionID == institutionId)
                .Select(s => new { s.StaffRoleID, s.StaffCode })
                .ToListAsync();

            foreach (var row in roles)
            {
                row.Prefix = prefixes.GetValueOrDefault(row.StaffRoleID);
                row.StaffCount = codesByRole.Count(c => c.StaffRoleID == row.StaffRoleID);
                if (!string.IsNullOrEmpty(row.Prefix))
                {
                    row.NextCode = StaffCodeGenerator.NextCode(row.Prefix, codesByRole
                        .Where(c => c.StaffRoleID == row.StaffRoleID && c.StaffCode.StartsWith(row.Prefix))
                        .Select(c => c.StaffCode));
                }
            }

            return Partial("_CodeSettingsTable", roles);
        }

        // Same rules as GRRITSchoolPortal's SaveStaffCodeSetting: blank prefixes are skipped,
        // prefixes are trimmed and upper-cased, existing settings are updated in place.
        public async Task<IActionResult> OnPostSaveAsync(int institutionId, List<int> staffRoleIds, List<string?> prefixes)
        {
            try
            {
                if (institutionId <= 0)
                {
                    return new JsonResult(new { success = false, message = "Please select an institution." });
                }

                if (staffRoleIds == null || prefixes == null || staffRoleIds.Count == 0 || staffRoleIds.Count != prefixes.Count)
                {
                    return new JsonResult(new { success = false, message = "Please enter at least one staff code prefix." });
                }

                var entered = new Dictionary<int, string>();
                for (int i = 0; i < staffRoleIds.Count; i++)
                {
                    var prefix = prefixes[i]?.Trim().ToUpperInvariant();
                    if (string.IsNullOrEmpty(prefix))
                    {
                        continue;
                    }
                    if (!PrefixPattern.IsMatch(prefix))
                    {
                        return new JsonResult(new { success = false, message = $"\"{prefix}\" is not a valid prefix. Use up to 10 letters or digits." });
                    }
                    entered[staffRoleIds[i]] = prefix;
                }

                if (entered.Count == 0)
                {
                    return new JsonResult(new { success = false, message = "Please enter at least one staff code prefix." });
                }

                // Roles must belong to this institution.
                var validRoleIds = await _context.StaffRoles
                    .Where(r => r.OrganisationID == institutionId && entered.Keys.Contains(r.StaffRoleID))
                    .Select(r => r.StaffRoleID)
                    .ToListAsync();
                if (validRoleIds.Count != entered.Count)
                {
                    return new JsonResult(new { success = false, message = "One or more staff roles do not belong to this institution." });
                }

                var existing = await _context.StaffCodeSettings
                    .Where(s => s.InstitutionID == institutionId)
                    .ToListAsync();

                // Two roles sharing a prefix would generate the same staff codes.
                var finalPrefixes = existing
                    .Where(s => !entered.ContainsKey(s.StaffRoleID))
                    .Select(s => new { s.StaffRoleID, Prefix = s.StaffCodePrefix.ToUpperInvariant() })
                    .Concat(entered.Select(e => new { StaffRoleID = e.Key, Prefix = e.Value }));
                var duplicate = finalPrefixes.GroupBy(p => p.Prefix).FirstOrDefault(g => g.Count() > 1);
                if (duplicate != null)
                {
                    return new JsonResult(new { success = false, message = $"Prefix \"{duplicate.Key}\" is used by more than one staff role. Each role needs its own prefix." });
                }

                foreach (var (roleId, prefix) in entered)
                {
                    var setting = existing.FirstOrDefault(s => s.StaffRoleID == roleId);
                    if (setting != null)
                    {
                        setting.StaffCodePrefix = prefix;
                    }
                    else
                    {
                        _context.StaffCodeSettings.Add(new StaffCodeSetting
                        {
                            InstitutionID = institutionId,
                            StaffRoleID = roleId,
                            StaffCodePrefix = prefix,
                            CreatedDate = DateTime.Now
                        });
                    }
                }

                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true, message = "Staff code settings saved." });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = "Could not save staff code settings: " + ex.Message });
            }
        }
    }
}
