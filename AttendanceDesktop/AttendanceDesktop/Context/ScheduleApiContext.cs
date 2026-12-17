using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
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
        public string Email { get; set; }
        public int RoleId { get; set; }
        public string Password { get; set; }

        public string GetFullName()
        {
            List<string> parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(LastName)) parts.Add(LastName.Trim());
            if (!string.IsNullOrWhiteSpace(FirstName)) parts.Add(FirstName.Trim());
            if (!string.IsNullOrWhiteSpace(MiddleName)) parts.Add(MiddleName.Trim());
            return string.Join(" ", parts);
        }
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
        public List<StudyScheduleTeacherDto> ScheduleTeachers { get; set; }
    }

    public class ScheduleLessonItem
    {
        public int ScheduleId { get; set; }
        public int NumberPair { get; set; }
        public int DayOfWeek { get; set; }
        public DateTime? Date { get; set; }
        public bool IsFromSchedule { get; set; }
        public int TeacherId { get; set; }
        public string GroupName { get; set; }
        public string DisciplineName { get; set; }
        public string DisciplineCode { get; set; }
        public string TeacherName { get; set; }
    }

    public class ScheduleApiContext
    {
        private const string BaseUrl = "https://15f4lggn-7079.eun1.devtunnels.ms/";
        private readonly HttpClient _httpClient;

        static ScheduleApiContext()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            ServicePointManager.ServerCertificateValidationCallback += (sender, cert, chain, sslPolicyErrors) => true;
        }

        public ScheduleApiContext()
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(BaseUrl),
                Timeout = TimeSpan.FromSeconds(10)
            };
            _httpClient.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
        }

        public static string NormalizeGroupName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "";

            string upper = raw.Trim().ToUpperInvariant();
            StringBuilder sb = new StringBuilder(upper.Length);

            foreach (char ch in upper)
            {
                if (ch == ' ' || ch == '-' || ch == '–' || ch == '—' || ch == '_')
                    continue;

                switch (ch)
                {


                    case 'A': sb.Append('А'); break;
                    case 'B': sb.Append('В'); break;
                    case 'C': sb.Append('С'); break;
                    case 'E': sb.Append('Е'); break;
                    case 'H': sb.Append('Н'); break;
                    case 'K': sb.Append('К'); break;
                    case 'M': sb.Append('М'); break;
                    case 'O': sb.Append('О'); break;
                    case 'P': sb.Append('Р'); break;
                    case 'T': sb.Append('Т'); break;
                    case 'X': sb.Append('Х'); break;
                    default: sb.Append(ch); break;
                }
            }

            return sb.ToString();
        }

        private async Task<List<T>>GetListSafeAsync<T>(string endpoint)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync(endpoint);
                if (!response.IsSuccessStatusCode)
                {
                    ActionLogger.Add("Расписание", endpoint + " -> HTTP " + (int)response.StatusCode);
                    return new List<T>();
                }

                string json = await response.Content.ReadAsStringAsync();
                List<T> items = JsonConvert.DeserializeObject < List < T>>(json);
                return items ?? new List<T>();
            }
            catch (Exception ex)
            {
                ActionLogger.Add("Расписание", "Ошибка " + endpoint + ": " + ex.Message);
                return new List<T>();
            }
        }

        public async Task<List<StudyTeacherDto>> GetTeachersAsync()
        {
            return await GetListSafeAsync<StudyTeacherDto>("api/Teacher");
        }

        public async Task<StudyTeacherDto> LoginTeacherAsync(string login, string password)
        {
            string cleanLogin = (login ?? "").Trim();
            string cleanPassword = password ?? "";

            if (string.IsNullOrWhiteSpace(cleanLogin))
                return null;

            List<StudyTeacherDto> teachers = await GetTeachersAsync();

            StudyTeacherDto matched = teachers.FirstOrDefault(t =>
                (!string.IsNullOrWhiteSpace(t.Email) &&
                 string.Equals(t.Email.Trim(), cleanLogin, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(t.LastName) &&
                 string.Equals(t.LastName.Trim(), cleanLogin, StringComparison.OrdinalIgnoreCase)));

            if (matched == null)
                return null;

            if (!string.IsNullOrEmpty(matched.Password) && matched.Password != cleanPassword)
                return null;

            return matched;
        }

        public async Task<List<ScheduleLessonItem>> GetScheduleLessonsAsync()
        {
            Task < List < StudyScheduleDto>> schedulesTask = GetListSafeAsync<StudyScheduleDto>("api/Schedule");
            Task < List < StudyTeacherSubjectDto>> linksTask = GetListSafeAsync<StudyTeacherSubjectDto>("api/TeacherSubjects");
            Task < List < StudyDisciplineDto>> disciplinesTask = GetListSafeAsync<StudyDisciplineDto>("api/Disciplines");
            Task < List < StudyTeacherDto>> teachersTask = GetListSafeAsync<StudyTeacherDto>("api/Teacher");
            Task < List < StudyGroupDto>> groupsTask = GetListSafeAsync<StudyGroupDto>("api/Group");

            await Task.WhenAll(schedulesTask, linksTask, disciplinesTask, teachersTask, groupsTask);

            List<StudyScheduleDto> schedules = schedulesTask.Result;
            List<StudyTeacherSubjectDto> links = linksTask.Result;

            Dictionary<int, StudyTeacherSubjectDto> linksById = BuildMap(links, x => x.Id);
            Dictionary<int, StudyDisciplineDto> disciplinesById = BuildMap(disciplinesTask.Result, x => x.Id);
            Dictionary<int, StudyTeacherDto> teachersById = BuildMap(teachersTask.Result, x => x.Id);
            Dictionary<int, StudyGroupDto> groupsById = BuildMap(groupsTask.Result, x => x.Id);

            ActionLogger.Add("Расписание",
                "Получено из StudyBD: Schedule=" + schedules.Count +
                ", TeacherSubjects=" + links.Count +
                ", Groups=" + groupsById.Count +
                ", Disciplines=" + disciplinesById.Count +
                ", Teachers=" + teachersById.Count);

            List<ScheduleLessonItem> result = new List<ScheduleLessonItem>();
            HashSet<int> usedTeacherSubjectIds = new HashSet<int>();

            foreach (StudyScheduleDto sch in schedules)
            {
                if (sch.ScheduleTeachers == null || sch.ScheduleTeachers.Count == 0)
                    continue;

                foreach (StudyScheduleTeacherDto st in sch.ScheduleTeachers)
                {
                    StudyTeacherSubjectDto link = st.TeacherSubjects;
                    if (link == null)
                        linksById.TryGetValue(st.TeacherSubjectsId, out link);

                    if (link == null)
                        continue;

                    usedTeacherSubjectIds.Add(link.Id);
                    ScheduleLessonItem item = BuildLessonItem(link, sch.Id, sch.NumberPair, disciplinesById, teachersById, groupsById);
                    item.DayOfWeek = sch.DayOfWeek;
                    item.Date = sch.Date;
                    item.IsFromSchedule = true;

                    if (!string.IsNullOrWhiteSpace(item.GroupName))
                        result.Add(item);
                }
            }

            Dictionary<string, int> nextPairByGroup = new Dictionary<string, int>();
            foreach (ScheduleLessonItem existing in result)
            {
                string key = existing.TeacherId + "_" + NormalizeGroupName(existing.GroupName);
                int currentMax;
                if (!nextPairByGroup.TryGetValue(key, out currentMax) || existing.NumberPair > currentMax)
                    nextPairByGroup[key] = existing.NumberPair;
            }

            foreach (StudyTeacherSubjectDto link in links)
            {
                if (usedTeacherSubjectIds.Contains(link.Id))
                    continue;

                ScheduleLessonItem item = BuildLessonItem(link, link.Id, 0, disciplinesById, teachersById, groupsById);
                item.IsFromSchedule = false;

                if (string.IsNullOrWhiteSpace(item.GroupName))
                    continue;

                string key = item.TeacherId + "_" + NormalizeGroupName(item.GroupName);
                int nextPair;
                nextPairByGroup.TryGetValue(key, out nextPair);
                nextPair++;
                nextPairByGroup[key] = nextPair;
                item.NumberPair = nextPair;

                result.Add(item);
            }

            return result;
        }

        private ScheduleLessonItem BuildLessonItem(
            StudyTeacherSubjectDto link,
            int scheduleId,
            int numberPair,
            Dictionary<int, StudyDisciplineDto> disciplinesById,
            Dictionary<int, StudyTeacherDto> teachersById,
            Dictionary<int, StudyGroupDto> groupsById)
        {
            StudyDisciplineDto disc = link.Disciplines;
            if (disc == null)
                disciplinesById.TryGetValue(link.DisciplinesId, out disc);

            StudyTeacherDto teacher = link.Teacher;
            if (teacher == null)
                teachersById.TryGetValue(link.TeacherId, out teacher);

            StudyGroupDto group = link.Group;
            if (group == null)
                groupsById.TryGetValue(link.GroupId, out group);

            return new ScheduleLessonItem
            {
                ScheduleId = scheduleId,
                NumberPair = numberPair,
                TeacherId = teacher != null ? teacher.Id : link.TeacherId,
                GroupName = group != null && group.Name != null ? group.Name.Trim() : "",
                DisciplineName = disc != null && !string.IsNullOrWhiteSpace(disc.Name) ? disc.Name.Trim() : "Без дисциплины",
                DisciplineCode = disc != null && disc.Code != null ? disc.Code.Trim() : "",
                TeacherName = teacher != null && !string.IsNullOrWhiteSpace(teacher.GetFullName()) ? teacher.GetFullName() : "Преподаватель не указан"
            };
        }

        private Dictionary<int, T> BuildMap<T>(List<T> items, Func<T, int> keySelector)
        {
            Dictionary<int, T> map = new Dictionary<int, T>();
            foreach (T item in items)
            {
                int key = keySelector(item);
                if (!map.ContainsKey(key))
                    map[key] = item;
            }
            return map;
        }
    }
}