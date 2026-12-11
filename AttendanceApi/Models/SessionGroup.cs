namespace AttendanceApi.Models
{
    public class SessionGroup
    {
        public int IdSession { get; set; }
        public int IdGroup { get; set; }

        public AttendanceSession? Session { get; set; }
        public Group? Group { get; set; }
    }
}
