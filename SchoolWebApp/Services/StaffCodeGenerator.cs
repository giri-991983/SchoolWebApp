using Microsoft.EntityFrameworkCore;
using SchoolWebApp.Data;

namespace SchoolWebApp.Services
{
    // Staff codes follow GRRITSchoolPortal: <role prefix><running number, 4 digits>,
    // counted per institution and staff role (TS0001, TS0002, ...).
    public static class StaffCodeGenerator
    {
        public static async Task<string> NextCodeAsync(ApplicationDbContext context, int institutionId, int staffRoleId, string prefix)
        {
            var codes = await context.StaffDetails
                .Where(s => s.InstitutionID == institutionId && s.StaffRoleID == staffRoleId && s.StaffCode.StartsWith(prefix))
                .Select(s => s.StaffCode)
                .ToListAsync();

            return NextCode(prefix, codes);
        }

        public static string NextCode(string prefix, IEnumerable<string> existingCodes)
        {
            // Codes that don't end in a number (typed by hand, old data) are ignored
            // instead of failing the whole save.
            int max = existingCodes
                .Select(code => int.TryParse(code.Substring(prefix.Length), out var n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max();

            return prefix + (max + 1).ToString("D4");
        }
    }
}
