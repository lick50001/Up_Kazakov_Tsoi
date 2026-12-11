namespace AttendanceApi.Models
{
    public class QrToken
    {
        public int Id { get; set; }
        public int IdLesson { get; set; }
        public int? IdTargetStudent { get; set; }
        public string Token { get; set; } = string.Empty;
        public string TokenType { get; set; } = "Initial";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime ExpiresAt { get; set; }
        public bool IsUsed { get; set; }

        public StudentDevice? TargetStudent { get; set; }
    }
}