using System;

namespace AttendanceDesktop.Models
{
    public class AttendanceRecordDto
    {
        public int Id { get; set; }
        public int IdLesson { get; set; }
        public int IdStudent { get; set; }
        public string Status { get; set; }
        public DateTime? CheckInTime { get; set; }
        public bool IsRecovered { get; set; }
        public DateTime? LastUpdated { get; set; }
        public string ExcuseStatus { get; set; }
    }
}