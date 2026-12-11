namespace AttendanceApi.Models
{
    public class TeacherAuth
    {
        public int IdTeacher { get; set; }
        public string Hash_password { get; set; } = string.Empty;
    }
}