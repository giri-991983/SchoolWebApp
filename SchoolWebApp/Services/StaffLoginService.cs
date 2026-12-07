using System.Net.Http.Json;

namespace SchoolWebApp.Services
{
    // Creates the staff member's sign-in on the GRR IT SSO server, the same call
    // GRRITSchoolPortal makes when it adds staff: username and first password are the
    // staff code, the role is the access level, and the claims tie the login to the
    // institution and staff record.
    //
    // Turned off when "StaffSso:BaseUrl" is empty.
    public class StaffLoginService
    {
        public const string ClientName = "StaffSso";
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<StaffLoginService> _logger;

        public StaffLoginService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<StaffLoginService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        public bool IsEnabled => !string.IsNullOrWhiteSpace(_configuration["StaffSso:BaseUrl"]);

        public class Result
        {
            public bool Created { get; set; }
            public string? UserId { get; set; }
            public string? Error { get; set; }
        }

        public async Task<Result> RegisterAsync(string staffCode, string? email, string accessLevel, int institutionId, int staffId, string fullName)
        {
            if (!IsEnabled)
            {
                return new Result { Error = "Staff sign-in creation is turned off (StaffSso:BaseUrl is not set)." };
            }

            var payload = new
            {
                UserName = staffCode,
                Email = email,
                Password = staffCode,
                Roles = new List<string> { accessLevel.ToUpperInvariant() },
                Claims = new List<object>
                {
                    new { ClaimType = "InstitutionID", ClaimValue = institutionId.ToString() },
                    new { ClaimType = "StaffID", ClaimValue = staffId.ToString() },
                    new { ClaimType = "StaffName", ClaimValue = fullName }
                }
            };

            try
            {
                var client = _httpClientFactory.CreateClient(ClientName);
                var response = await client.PostAsJsonAsync("api/UserRegister/register", payload);
                if (!response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("SSO register for {StaffCode} failed: {Status} {Body}", staffCode, (int)response.StatusCode, body);
                    return new Result { Error = $"The sign-in server answered {(int)response.StatusCode}." };
                }

                var result = await response.Content.ReadFromJsonAsync<RegisterResponse>();
                return new Result { Created = !string.IsNullOrEmpty(result?.UserId), UserId = result?.UserId, Error = result?.UserId == null ? result?.Message : null };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SSO register for {StaffCode} failed", staffCode);
                return new Result { Error = "Could not reach the sign-in server." };
            }
        }

        private class RegisterResponse
        {
            public string? Message { get; set; }
            public string? UserId { get; set; }
        }
    }
}
