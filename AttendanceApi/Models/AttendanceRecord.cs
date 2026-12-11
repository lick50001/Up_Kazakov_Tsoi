namespace AttendanceApi.Models
{
    public class AttendanceRecord
    {
        public int Id { get; set; }
        public int IdSession { get; set; }
        public int IdStudent { get; set; }
        public string Status { get; set; } = "Absent";
        public DateTime? CheckInTime { get; set; }
        public bool IsRecovered { get; set; }
        public DateTime LastUpdated { get; set; } = DateTime.Now;

        public AttendanceSession? Session { get; set; }
        public Student? Student { get; set; }
    }
}
