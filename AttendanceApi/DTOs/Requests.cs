namespace AttendanceApi.DTOs
{
    public record TeacherLoginRequest(int IdTeacher, string Password);
    public record BindDeviceRequest(int IdStudent, string DeviceId);
    public record StartLessonRequest(int IdLesson, List<int> StudentIds);
    public record RecoverStudentRequest(int IdLesson, int IdStudent);
    public record ScanQrRequest(string Token, int IdStudent, string DeviceId);
    public record AbsenceDto(int IdLesson, int IdStudent);
    public record UpdateExcuseStatusRequest(int IdLesson, int IdStudent, int? ExcuseStatus);
}
