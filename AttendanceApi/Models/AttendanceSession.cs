namespace AttendanceApi.Models
{
    public class AttendanceSession
    {
        public int Id { get; set; }
        public int IdTeacher { get; set; }
        public int IdDiscipline { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; } = DateTime.Now;
        public string Status { get; set; } = "Active";

        public Teacher? Teacher { get; set; }
        public Discipline? Discipline { get; set; }
        public List<SessionGroup> SessionGroups { get; set; } = new();
        public List<AttendanceRecord> Records{ get; set; } = new();
        public List<QrToken> QrTokens { get; set; } = new();

    }
}
