public class StudentItemDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; }
    public bool IsStudent { get; set; }
    public bool LivesInDormitory { get; set; }
    public int? GroupId { get; set; }
    public string GroupName { get; set; }

    public string DisplayGroup => string.IsNullOrWhiteSpace(GroupName) ? "Без группы" : GroupName;
}