namespace AttendanceApi.Models
{
    public class Student
    {
        public int Id { get; set; }
        public int IdGroup { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Login {  get; set; } = string.Empty;
        public string Hash_password { get; set; } = string.Empty;
        public string? DeviceId { get; set; }

        public Group? Group { get; set; }

    }
}
