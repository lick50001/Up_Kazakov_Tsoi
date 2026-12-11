namespace AttendanceApi.Models
{
    public class TeacherDiscipline
    {
        public int IdTeacher { get; set; }
        public int IdDiscipline { get; set; }
        public Teacher? Teacher { get; set; }
        public Discipline? Discipline { get; set; }
    }
}
