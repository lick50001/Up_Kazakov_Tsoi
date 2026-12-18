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

    public class HiringUserDto
    {
        public long UserId { get; set; }
        public string Login { get; set; }
        public string Email { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string MiddleName { get; set; }
        public long RoleId { get; set; }
    }

    public class HiringEmployeeDto
    {
        public long EmployeeId { get; set; }
        public long UserId { get; set; }
        public string PositionName { get; set; }
        public string EmploymentStatus { get; set; }
        public HiringUserDto User { get; set; }
    }

    public class StudyTeacherDto
    {
        public int Id { get; set; }
        public long? EmployeeId { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string Login { get; set; }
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
        private const string BaseUrl = "https://wlwm1j9s-7079.euw.devtunnels.ms/";
        private const string HiringBaseUrl = "http://10.111.66.32:5150/";

        private readonly HttpClient _httpClient;
        private readonly HttpClient _hiringClient;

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

            _hiringClient = new HttpClient
            {
                BaseAddress = new Uri(HiringBaseUrl),
                Timeout = TimeSpan.FromSeconds(6)
            };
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

        private async Task<List<T>> GetListSafeAsync<T>(HttpClient client, string sourceName, string endpoint)
        {
            try
            {
                HttpResponseMessage response = await client.GetAsync(endpoint);
                if (!response.IsSuccessStatusCode)
                {
                    ActionLogger.Add(sourceName, endpoint + " -> HTTP " + (int)response.StatusCode);
                    return new List<T>();
                }

                string json = await response.Content.ReadAsStringAsync();
                List<T> items = JsonConvert.DeserializeObject < List < T>>(json);
                return items ?? new List<T>();
            }
            catch (Exception ex)
            {
                ActionLogger.Add(sourceName, "Ошибка " + endpoint + ": " + ex.Message);
                return new List<T>();
            }
        }

        public async Task<List<StudyTeacherDto>> GetTeachersAsync()
        {
            Task < List < StudyTeacherDto>> studyTask = GetListSafeAsync<StudyTeacherDto>(_httpClient, "Расписание", "api/Teacher");
            Task < List < HiringEmployeeDto>> hiringTask = GetListSafeAsync<HiringEmployeeDto>(_hiringClient, "Найм", "api/Employees");

            await Task.WhenAll(studyTask, hiringTask);

            List<StudyTeacherDto> studyTeachers = studyTask.Result;
            List<HiringEmployeeDto> hiringEmployees = hiringTask.Result;

            if (hiringEmployees.Count > 0)
            {
                Dictionary<long, HiringEmployeeDto> byEmployeeId = new Dictionary<long, HiringEmployeeDto>();
                foreach (HiringEmployeeDto emp in hiringEmployees)
                {
                    if (emp.EmployeeId > 0 && !byEmployeeId.ContainsKey(emp.EmployeeId))
                        byEmployeeId[emp.EmployeeId] = emp;
                }

                foreach (StudyTeacherDto teacher in studyTeachers)
                {
                    HiringEmployeeDto matchedEmp = null;

                    if (teacher.EmployeeId.HasValue && teacher.EmployeeId.Value > 0)
                    {
                        byEmployeeId.TryGetValue(teacher.EmployeeId.Value, out matchedEmp);
                    }

                    if (matchedEmp == null && !string.IsNullOrWhiteSpace(teacher.LastName


))
                    {
                        matchedEmp = hiringEmployees.FirstOrDefault(e =>
                            e.User != null &&
                            string.Equals((e.User.LastName ?? "").Trim(), teacher.LastName.Trim(), StringComparison.OrdinalIgnoreCase) &&
                            (string.IsNullOrWhiteSpace(teacher.FirstName) ||
                             string.Equals((e.User.FirstName ?? "").Trim(), teacher.FirstName.Trim(), StringComparison.OrdinalIgnoreCase)));
                    }

                    if (matchedEmp != null && matchedEmp.User != null)
                    {
                        if (!teacher.EmployeeId.HasValue || teacher.EmployeeId.Value <= 0)
                            teacher.EmployeeId = matchedEmp.EmployeeId;

                        if (string.IsNullOrWhiteSpace(teacher.Email))
                            teacher.Email = matchedEmp.User.Email;

                        if (string.IsNullOrWhiteSpace(teacher.Login))
                            teacher.Login = matchedEmp.User.Login;
                    }
                }
            }

            return studyTeachers;
        }

        public async Task<StudyTeacherDto> LoginTeacherAsync(string login, string password)
        {
            string cleanLogin = (login ?? "").Trim();
            string cleanPassword = password ?? "";

            if (string.IsNullOrWhiteSpace(cleanLogin))
                return null;

            List<StudyTeacherDto> teachers = await GetTeachersAsync();

            // Сначала ищем записи с привязанным EmployeeId > 0 (чтобы обходить дубли с employeeId = 0)
            List<StudyTeacherDto> ordered = teachers
                .OrderByDescending(t => t.EmployeeId.HasValue && t.EmployeeId.Value > 0)
                .ThenBy(t => t.Id)
                .ToList();

            StudyTeacherDto matched = ordered.FirstOrDefault(t =>
                (!string.IsNullOrWhiteSpace(t.Login) &&
                 string.Equals(t.Login.Trim(), cleanLogin, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(t.Email) &&
                 string.Equals(t.Email.Trim(), cleanLogin, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(t.LastName) &&
                 string.Equals(t.LastName.Trim(), cleanLogin, StringComparison.OrdinalIgnoreCase)));

            if (matched == null)
                return null;

            if (matched.EmployeeId.HasValue && matched.EmployeeId.Value > 0 &&
                (!string.IsNullOrWhiteSpace(matched.Login) || !string.IsNullOrWhiteSpace(matched.Email)))
            {
                string authLogin = !string.IsNullOrWhiteSpace(matched.Login) ? matched.Login.Trim() : matched.Email.Trim();
                bool? hiringAuthOk = await TryVerifyHiringPasswordAsync(authLogin, cleanPassword);
                if (hiringAuthOk == false)
                    return null;
            }
            else if (!string.IsNullOrEmpty(matched.Password) && matched.Password != cleanPassword)
            {
                return null;
            }

            return matched;
        }

        private async Task<bool?> TryVerifyHiringPasswordAsync(string login, string password)
        {
            try
            {
                string json = JsonConvert.SerializeObject(new
                {
                    login = login,
                    password = password
                });

                using (StringContent content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await _hiringClient.PostAsync("api/Auth/login", content);

                    if (response.IsSuccessStatusCode)
                    {
                        ActionLogger.Add("Найм", "Пароль подтверждён через TeacherHiring API для " + login);


                        return true;
                    }

                    if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden)
                    {
                        ActionLogger.Add("Найм", "Неверный пароль в TeacherHiring API для " + login);
                        return false;
                    }

                    ActionLogger.Add("Найм", "api/Auth/login вернул HTTP " + (int)response.StatusCode + ", вход по сопоставлению");
                    return null;
                }
            }
            catch (Exception ex)
            {
                ActionLogger.Add("Найм", "Проверка пароля недоступна: " + ex.Message);
                return null;
            }
        }

        public async Task<List<ScheduleLessonItem>> GetScheduleLessonsAsync()
        {
            Task < List < StudyScheduleDto>> schedulesTask = GetListSafeAsync<StudyScheduleDto>(_httpClient, "Расписание", "api/Schedule");
            Task < List < StudyTeacherSubjectDto>> linksTask = GetListSafeAsync<StudyTeacherSubjectDto>(_httpClient, "Расписание", "api/TeacherSubjects");
            Task < List < StudyDisciplineDto>> disciplinesTask = GetListSafeAsync<StudyDisciplineDto>(_httpClient, "Расписание", "api/Disciplines");
            Task < List < StudyTeacherDto>> teachersTask = GetListSafeAsync<StudyTeacherDto>(_httpClient, "Расписание", "api/Teacher");
            Task < List < StudyGroupDto>> groupsTask = GetListSafeAsync<StudyGroupDto>(_httpClient, "Расписание", "api/Group");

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