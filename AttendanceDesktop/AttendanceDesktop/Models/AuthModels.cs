using Newtonsoft.Json;

namespace AttendanceDesktop.Models
{
    public class OrganizationLoginRequest
    {
        [JsonProperty("login")]
        public string Login { get; set; }

        [JsonProperty("password")]
        public string Password { get; set; }
    }

    public class AuthResult
    {
        public bool IsSuccess { get; set; }
        public string ResponseBody { get; set; }
        public string ErrorMessage { get; set; }
    }
}