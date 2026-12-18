using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using AttendanceDesktop.Pages;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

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
        public string PersonnelNumber { get; set; }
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
        public string PersonnelNumber { get; set; }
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
                Timeout = TimeSpan.FromSeconds(8)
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

        private static string ToLatinLookalikes(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            StringBuilder sb = new StringBuilder(input.Length);
            foreach (char ch in input)
            {
                switch (ch)
                {
                    case 'А': sb.Append('A'); break;
                    case 'а': sb.Append('a'); break;
                    case 'В': sb.Append('B'); break;
                    case 'С': sb.Append('C'); break;
                    case 'с': sb.Append('c'); break;
                    case 'Е': sb.Append('E'); break;
                    case 'е': sb.Append('e'); break;
                    case 'Н': sb.Append('H'); break;
                    case 'К': sb.Append('K'); break;
                    case 'к': sb.Append('k'); break;
                    case 'М': sb.Append('M'); break;
                    case 'О': sb.Append('O'); break;
                    case 'о': sb.Append('o'); break;
                    case 'Р': sb.Append('P'); break;
                    case 'р': sb.Append('p'); break;
                    case 'Т': sb.Append('T'); break;
                    case 'Х': sb.Append('X'); break;
                    case 'х': sb.Append('x'); break;
                    default: sb.Append(ch); break;
                }
            }
            return sb.ToString();
        }

        private static string ToCyrillicLookalikes(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            StringBuilder sb = new StringBuilder(input.Length);
            foreach (char ch in input)
            {
                switch (ch)
                {
                    case 'A': sb.Append('А'); break;
                    case 'a': sb.Append('а'); break;
                    case 'B': sb.Append('В'); break;
                    case 'C': sb.Append('С'); break;
                    case 'c': sb.Append('с'); break;
                    case 'E': sb.Append('Е'); break;
                    case 'e': sb.Append('е'); break;
                    case 'H': sb.Append('Н'); break;


                    case 'K': sb.Append('К'); break;
                    case 'k': sb.Append('к'); break;
                    case 'M': sb.Append('М'); break;
                    case 'O': sb.Append('О'); break;
                    case 'o': sb.Append('о'); break;
                    case 'P': sb.Append('Р'); break;
                    case 'p': sb.Append('р'); break;
                    case 'T': sb.Append('Т'); break;
                    case 'X': sb.Append('Х'); break;
                    case 'x': sb.Append('х'); break;
                    default: sb.Append(ch); break;
                }
            }
            return sb.ToString();
        }

        private static bool EqualsNormalizedLogin(string a, string b)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
                return false;

            string normA = ToLatinLookalikes(a.Trim()).ToUpperInvariant();
            string normB = ToLatinLookalikes(b.Trim()).ToUpperInvariant();
            return normA == normB;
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
            return await GetListSafeAsync<StudyTeacherDto>(_httpClient, "Расписание", "api/Teacher");
        }

        public async Task<StudyTeacherDto> LoginTeacherAsync(string login, string password)
        {
            string cleanLogin = (login ?? "").Trim();
            string cleanPassword = password ?? "";

            if (string.IsNullOrWhiteSpace(cleanLogin))
                return null;

            List<string> loginVariants = new List<string> { cleanLogin };
            string latinVariant = ToLatinLookalikes(cleanLogin);
            string cyrillicVariant = ToCyrillicLookalikes(cleanLogin);

            if (!loginVariants.Contains(latinVariant)) loginVariants.Add(latinVariant);
            if (!loginVariants.Contains(cyrillicVariant)) loginVariants.Add(cyrillicVariant);

            StudyTeacherDto hiringTeacher = null;
            foreach (string candidateLogin in loginVariants)
            {
                hiringTeacher = await TryIntegrationEmployeeLoginAsync(candidateLogin, cleanPassword);
                if (hiringTeacher != null)
                    break;
            }

            List<StudyTeacherDto> studyTeachers = await GetTeachersAsync();

            if (hiringTeacher != null)
            {
                StudyTeacherDto matchedStudy = MatchStudyTeacher(studyTeachers, hiringTeacher);
                if (matchedStudy != null)
                {
                    if (!matchedStudy.EmployeeId.HasValue || matchedStudy.EmployeeId.Value <= 0)
                        matchedStudy.EmployeeId = hiringTeacher.EmployeeId;
                    if (string.IsNullOrWhiteSpace(matchedStudy.Login))
                        matchedStudy.Login = hiringTeacher.Login;


                    if (string.IsNullOrWhiteSpace(matchedStudy.Email))
                        matchedStudy.Email = hiringTeacher.Email;
                    if (string.IsNullOrWhiteSpace(matchedStudy.PersonnelNumber))
                        matchedStudy.PersonnelNumber = hiringTeacher.PersonnelNumber;

                    ActionLogger.Add("Вход", "Сотрудник найма сопоставлен со StudyBD TeacherId=" + matchedStudy.Id);
                    return matchedStudy;
                }

                ActionLogger.Add("Вход", "Авторизован через найм (EmployeeId=" + (hiringTeacher.EmployeeId ?? 0) + "), в StudyBD пока не синхронизирован");
                return hiringTeacher;
            }

            List<HiringEmployeeDto> hiringEmployees = await GetListSafeAsync<HiringEmployeeDto>(_hiringClient, "Найм", "api/Employees");
            bool existsInHiring = hiringEmployees.Any(e =>
                EqualsNormalizedLogin(e.PersonnelNumber, cleanLogin) ||
                (e.User != null && (EqualsNormalizedLogin(e.User.Login, cleanLogin) || EqualsNormalizedLogin(e.User.Email, cleanLogin))));

            if (existsInHiring)
            {
                ActionLogger.Add("Вход", "Пользователь " + cleanLogin + " найден в найме, но пароль не подошёл");
                return null;
            }

            // 3. Запасной вход для старых преподавателей из StudyBD (без записи в найме, например по фамилии "Ощепков")
            StudyTeacherDto fallbackTeacher = studyTeachers
                .OrderByDescending(t => t.EmployeeId.HasValue && t.EmployeeId.Value > 0)
                .ThenBy(t => t.Id)
                .FirstOrDefault(t =>
                    (!string.IsNullOrWhiteSpace(t.Email) &&
                     string.Equals(t.Email.Trim(), cleanLogin, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(t.LastName) &&
                     string.Equals(t.LastName.Trim(), cleanLogin, StringComparison.OrdinalIgnoreCase)));

            if (fallbackTeacher == null)
                return null;

            if (!string.IsNullOrEmpty(fallbackTeacher.Password) && fallbackTeacher.Password != cleanPassword)
                return null;

            return fallbackTeacher;
        }

        private async Task<StudyTeacherDto> TryIntegrationEmployeeLoginAsync(string login, string password)
        {
            try
            {
                string payload = JsonConvert.SerializeObject(new
                {
                    login = login,
                    password = password
                });

                using (StringContent content = new StringContent(payload, Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await _hiringClient.PostAsync("api/integration/employee", content);
                    string body = await response.Content.ReadAsStringAsync();

                    if (!response.IsSuccessStatusCode)
                    {
                        ActionLogger.Add("Найм", "POST api/integration/employee (" + login + ") -> HTTP " + (int)response.StatusCode + " " + TrimShort(body));
                        return null;
                    }

                    ActionLogger.Add("Найм", "Успешный вход через api/integration/employee для " + login);
                    return ParseIntegrationEmployeeResponse(body, login);
                }
            }
            catch (Exception ex)
            {
                ActionLogger.Add("Найм", "Ошибка api/integration/employee: " + ex.Message);
                return null;
            }
        }

        private StudyTeacherDto ParseIntegrationEmployeeResponse(string rawJson, string usedLogin)
        {
            StudyTeacherDto dto = new StudyTeacherDto
            {
                Login = usedLogin,
                LastName = usedLogin
            };

            if (string.IsNullOrWhiteSpace(rawJson))
                return dto;

            try
            {
                JObject root = JObject.Parse(rawJson);
                JObject empObj = (root["employee"] as JObject) ?? (root["data"] as JObject) ?? root;
                JObject userObj = (empObj["user"] as JObject) ?? (root["user"] as JObject) ?? empObj;

                long employeeId = ReadLong(empObj, "employeeId", "id");
                if (employeeId == 0)
                    employeeId = ReadLong(root, "employeeId", "id");

                string firstName = ReadString(userObj, "firstName", "name");
                string lastName = ReadString(userObj, "lastName", "surname");
                string middleName = ReadString(userObj, "middleName", "patronymic");
                string fullName = ReadString(empObj, "fullName", "fio");
                if (string.IsNullOrWhiteSpace(fullName))
                    fullName = ReadString(root, "fullName", "fio");

                if (string.IsNullOrWhiteSpace(lastName) && !string.IsNullOrWhiteSpace(fullName))
                {
                    string[] parts = fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length > 0) lastName = parts[0];
                    if (parts.Length > 1) firstName = parts[1];
                    if (parts.Length > 2) middleName = parts[2];
                }

                dto.EmployeeId = employeeId > 0 ? (long?)employeeId : null;
                dto.Id = employeeId > 0 ? (int)employeeId : 0;
                dto.FirstName = firstName;
                dto.LastName = !string.IsNullOrWhiteSpace(lastName) ? lastName : usedLogin;
                dto.MiddleName = middleName;
                dto.Login = ReadString(userObj, "login") ?? usedLogin;
                dto.Email = ReadString(userObj, "email");
                dto.PersonnelNumber = ReadString(empObj, "personnelNumber");
                dto.RoleId = (int)ReadLong(userObj, "roleId");
            }
            catch (Exception ex)
            {
                ActionLogger.Add("Найм", "Не удалось разобрать ответ integration/employee: " + ex.Message);
            }

            return dto;
        }

        private StudyTeacherDto MatchStudyTeacher(List<StudyTeacherDto> studyTeachers, StudyTeacherDto hiringTeacher)
        {
            if (studyTeachers == null || studyTeachers.Count == 0 || hiringTeacher == null)
                return null;

            if (hiringTeacher.EmployeeId.HasValue && hiringTeacher.EmployeeId.Value > 0)
            {
                StudyTeacherDto byEmpId = studyTeachers.FirstOrDefault(t =>
                    t.EmployeeId.HasValue && t.EmployeeId.Value == hiringTeacher.EmployeeId.Value);
                if (byEmpId != null)
                    return byEmpId;
            }

            if (!string.IsNullOrWhiteSpace(hiringTeacher.LastName))
            {
                List<StudyTeacherDto> ordered = studyTeachers
                    .OrderByDescending(t => t.EmployeeId.HasValue && t.EmployeeId.Value > 0)
                    .ThenBy(t => t.Id)
                    .ToList();

                if (!string.IsNullOrWhiteSpace(hiringTeacher.FirstName))
                {
                    StudyTeacherDto byFullName = ordered.FirstOrDefault(t =>
                        string.Equals((t.LastName ?? "").Trim(), hiringTeacher.LastName.Trim(), StringComparison.OrdinalIgnoreCase) &&
                        string.Equals((t.FirstName ?? "").Trim(), hiringTeacher.FirstName.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (byFullName != null)
                        return byFullName;
                }

                StudyTeacherDto byLastName = ordered.FirstOrDefault(t =>
                    string.Equals((t.LastName ?? "").Trim(), hiringTeacher.LastName.Trim(), StringComparison.OrdinalIgnoreCase));
                if (byLastName != null)
                    return byLastName;
            }

            return null;
        }

        private static string ReadString(JObject obj, params string[] keys)
        {
            if (obj == null)
                return null;

            foreach (string key in keys)
            {
                JProperty prop = obj.Properties().FirstOrDefault(p => string.Equals(p.Name, key, StringComparison.OrdinalIgnoreCase));
                if (prop != null && prop.Value != null && prop.Value.Type != JTokenType.Null)
                {
                    string val = prop.Value.ToString().Trim();
                    if (!string.IsNullOrEmpty(val))
                        return val;
                }
            }
            return null;
        }

        private static long ReadLong(JObject obj, params string[] keys)
        {
            string str = ReadString(obj, keys);
            long parsed;
            return long.TryParse(str, out parsed) ? parsed : 0;
        }

        private static string TrimShort(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "";

            string clean = text.Replace("\r", " ").Replace("\n", " ").Trim();
            return clean.Length > 120 ? clean.Substring(0, 120) + "..." : clean;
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