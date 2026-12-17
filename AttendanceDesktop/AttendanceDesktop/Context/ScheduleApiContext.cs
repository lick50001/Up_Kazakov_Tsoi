using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace AttendanceDesktop.Context
{
    public class StudyGroupDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class StudyDisciplineDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
    }

    public class StudyTeacherDto
    {
        public int Id { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }

        public string GetFullName()
        {
            List<string> parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(LastName)) parts.Add(LastName.Trim());
            if (!string.IsNullOrWhiteSpace(FirstName)) parts.Add(FirstName.Trim());
            if (!string.IsNullOrWhiteSpace(MiddleName)) parts.Add(MiddleName.Trim());
            return string.Join(" ", parts);
        }
    }

    public class StudyRoomDto
    {
        public int Id { get; set; }
        public string Number { get; set; }
    }

    public class StudyTeacherSubjectDto
    {
        public int Id { get; set; }
        public int DisciplinesId { get; set; }
        public int TeacherId { get; set; }
        public int GroupId { get; set; }
        public StudyDisciplineDto Disciplines { get; set; }
        public StudyTeacherDto Teacher { get; set; }
        public StudyGroupDto Group { get; set; }
    }

    public class StudyScheduleRoomDto
    {
        public int Id { get; set; }
        public int RoomId { get; set; }
        public int ScheduleId { get; set; }
        public StudyRoomDto Room { get; set; }
    }

    public class StudyScheduleTeacherDto
    {
        public int Id { get; set; }
        public int TeacherSubjectsId { get; set; }
        public int ScheduleId { get; set; }
        public StudyTeacherSubjectDto TeacherSubjects { get; set; }
    }

    public class StudyScheduleDto
    {
        public int Id { get; set; }
        public int NumberPair { get; set; }
        public int DayOfWeek { get; set; }
        public DateTime? Date { get; set; }
        public List<StudyScheduleRoomDto> ScheduleRooms { get; set; }
        public List<StudyScheduleTeacherDto> ScheduleTeachers { get; set; }
    }

    public class ScheduleLessonItem
    {
        public int ScheduleId { get; set; }
        public int NumberPair { get; set; }
        public string GroupName { get; set; }
        public string DisciplineName { get; set; }
        public string DisciplineCode { get; set; }
        public string TeacherName { get; set; }
        public string RoomNumber { get; set; }
    }

    public class ScheduleApiContext
    {
        private const string BaseUrl = "https://localhost:7079/";
        private readonly HttpClient _httpClient;

        static ScheduleApiContext()
        {
            ServicePointManager.ServerCertificateValidationCallback += (sender, cert, chain, sslPolicyErrors) => true;
        }

        public ScheduleApiContext()
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(BaseUrl),
                Timeout = TimeSpan.FromSeconds(10)
            };
        }

        private async Task<List<T>>GetListSafeAsync<T>(string endpoint)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync(endpoint);
                if (!response.IsSuccessStatusCode)
                    return new List<T>();

                string json = await response.Content.ReadAsStringAsync();
                List<T> items = JsonConvert.DeserializeObject<List<T>>(json);
                return items ?? new List<T>();
            }
            catch
            {
                return new List<T>();
            }
        }

        public async Task<List<ScheduleLessonItem>> GetScheduleLessonsAsync()
        {
            Task<List<StudyScheduleDto>> schedulesTask = GetListSafeAsync<StudyScheduleDto>("api/Schedule");
            Task<List<StudyTeacherSubjectDto>> linksTask = GetListSafeAsync<StudyTeacherSubjectDto>("api/TeacherSubjects");
            Task<List<StudyDisciplineDto>> disciplinesTask = GetListSafeAsync<StudyDisciplineDto>("api/Disciplines");
            Task<List<StudyTeacherDto>> teachersTask = GetListSafeAsync<StudyTeacherDto>("api/Teacher");
            Task<List<StudyGroupDto>> groupsTask = GetListSafeAsync<StudyGroupDto>("api/Group");
            Task<List<StudyRoomDto>> roomsTask = GetListSafeAsync<StudyRoomDto>("api/Rooms");

            await Task.WhenAll(schedulesTask, linksTask, disciplinesTask, teachersTask, groupsTask, roomsTask);

            List<StudyScheduleDto> schedules = schedulesTask.Result;
            Dictionary<int, StudyTeacherSubjectDto> linksById = linksTask.Result.ToDictionary(x => x.Id, x => x);
            Dictionary<int, StudyDisciplineDto> disciplinesById = disciplinesTask.Result.ToDictionary(x => x.Id, x => x);
            Dictionary<int, StudyTeacherDto> teachersById = teachersTask.Result.ToDictionary(x => x.Id, x => x);
            Dictionary<int, StudyGroupDto> groupsById = groupsTask.Result.ToDictionary(x => x.Id, x => x);
            Dictionary<int, StudyRoomDto> roomsById = roomsTask.Result.ToDictionary(x => x.Id, x => x);

            List<ScheduleLessonItem> result = new List<ScheduleLessonItem>();

            foreach (StudyScheduleDto sch in schedules)
            {
                string roomNumber = ResolveRoomNumber(sch, roomsById);

                if (sch.ScheduleTeachers == null || sch.ScheduleTeachers.Count == 0)
                    continue;

                foreach (StudyScheduleTeacherDto st in sch.ScheduleTeachers)
                {
                    StudyTeacherSubjectDto link = st.TeacherSubjects;
                    if (link == null && linksById.ContainsKey(st.TeacherSubjectsId))
                    {
                        link = linksById[st.TeacherSubjectsId];
                    }

                    if (link == null)
                        continue;

                    StudyDisciplineDto disc = link.Disciplines;
                    if (disc == null && disciplinesById.ContainsKey(link.DisciplinesId))
                        disc = disciplinesById[link.DisciplinesId];

                    StudyTeacherDto teacher = link.Teacher;
                    if (teacher == null && teachersById.ContainsKey(link.TeacherId))
                        teacher = teachersById[link.TeacherId];

                    StudyGroupDto group = link.Group;
                    if (group == null && groupsById.ContainsKey(link.GroupId))
                        group = groupsById[link.GroupId];

                    result.Add(new ScheduleLessonItem
                    {
                        ScheduleId = sch.Id,
                        NumberPair = sch.NumberPair,
                        GroupName = group != null ? group.Name : "",
                        DisciplineName = disc != null ? disc.Name : "Без дисциплины",
                        DisciplineCode = disc != null ? disc.Code : "",
                        TeacherName = teacher != null ? teacher.GetFullName() : "Преподаватель не указан",
                        RoomNumber = roomNumber
                    });
                }
            }

            if (result.Count == 0 && linksTask.Result.Count > 0)
            {
                int fallbackPair = 1;
                foreach (StudyTeacherSubjectDto link in linksTask.Result)
                {
                    StudyDisciplineDto disc = link.Disciplines ?? (disciplinesById.ContainsKey(link.DisciplinesId) ? disciplinesById[link.DisciplinesId] : null);
                    StudyTeacherDto teacher = link.Teacher ?? (teachersById.ContainsKey(link.TeacherId) ? teachersById[link.TeacherId] : null);
                    StudyGroupDto group = link.Group ?? (groupsById.ContainsKey(link.GroupId) ? groupsById[link.GroupId] : null);

                    result.Add(new ScheduleLessonItem
                    {
                        ScheduleId = link.Id,
                        NumberPair = fallbackPair++,
                        GroupName = group != null ? group.Name : "",
                        DisciplineName = disc != null ? disc.Name : "Без дисциплины",
                        DisciplineCode = disc != null ? disc.Code : "",
                        TeacherName = teacher != null ? teacher.GetFullName() : "Преподаватель не указан",
                        RoomNumber = "—"
                    });
                }
            }

            return result;
        }

        private string ResolveRoomNumber(StudyScheduleDto sch, Dictionary<int, StudyRoomDto> roomsById)
        {
            if (sch.ScheduleRooms == null || sch.ScheduleRooms.Count == 0)
                return "—";

            List<string> numbers = new List<string>();
            foreach (StudyScheduleRoomDto sr in sch.ScheduleRooms)
            {
                StudyRoomDto room = sr.Room;
                if (room == null && roomsById.ContainsKey(sr.RoomId))
                    room = roomsById[sr.RoomId];

                if (room != null && !string.IsNullOrWhiteSpace(room.Number))
                    numbers.Add(room.Number.Trim());
            }

            return numbers.Count > 0 ? string.Join(", ", numbers) : "—";
        }
    }
}