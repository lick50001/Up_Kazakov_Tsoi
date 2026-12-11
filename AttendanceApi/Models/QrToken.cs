namespace AttendanceApi.Models
{
    public class QrToken
    {
        public int Id { get; set; }
        public int IdSession { get; set; }
        public int? IdTargetStudent { get; set; }
        public string Token { get; set; } = string.Empty;
        public string TokenType {  get; set; } = "Initial";
        public DateTime CratedAt { get; set; } = DateTime.Now;
        public DateTime ExpiresAt {  get; set; }
        public bool IsUsed {  get; set; }

        public AttendanceSession? Session { get; set; }
        public Student? TargetStudent { get; set; }
    }
}
