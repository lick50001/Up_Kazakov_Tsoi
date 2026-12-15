using Newtonsoft.Json;

namespace AttendanceDesktop.Models
{
    public class EmployeeDto
    {
        [JsonProperty("employeeId")]
        public int EmployeeId { get; set; }

        [JsonProperty("userId")]
        public int UserId { get; set; }

        [JsonProperty("fullName")]
        public string FullName { get; set; }

        [JsonProperty("position")]
        public string Position { get; set; }

        [JsonProperty("personnelNumber")]
        public string PersonnelNumber { get; set; }

        [JsonProperty("employmentType")]
        public string EmploymentType { get; set; }

        [JsonProperty("hireDate")]
        public string HireDate { get; set; }
    }
}