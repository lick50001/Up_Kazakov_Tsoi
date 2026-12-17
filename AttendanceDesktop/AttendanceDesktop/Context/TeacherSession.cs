using AttendanceDesktop.Context;

namespace AttendanceDesktop.Context
{
    public static class TeacherSession
    {
        public static StudyTeacherDto CurrentTeacher { get; set; }

        public static bool IsLoggedIn
        {
            get { return CurrentTeacher != null; }
        }

        public static string DisplayName
        {
            get
            {
                if (CurrentTeacher == null)
                    return "Не авторизован";

                string name = CurrentTeacher.GetFullName();
                return !string.IsNullOrWhiteSpace(name) ? name : CurrentTeacher.Email;
            }
        }

        public static void Clear()
        {
            CurrentTeacher = null;
        }
    }
}