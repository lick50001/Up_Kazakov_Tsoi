namespace AttendanceApi.Models
{
    public class Teacher
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Hash_password { get; set; } = string.Empty;
    }
}
