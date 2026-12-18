using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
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
                Timeout = TimeSpan.FromSeconds(12)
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

        private async Task<List<JObject>> GetJObjectsSafeAsync(HttpClient client, string sourceName, string endpoint)
        {
            try
            {
                HttpResponseMessage response = await client.GetAsync(endpoint);
                if (!response.IsSuccessStatusCode)
                {
                    ActionLogger.Add(sourceName, endpoint + " -> HTTP " + (int)response.StatusCode);
                    return new List<JObject>();
                }

                string json = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(json))
                    return new List<JObject>();

                JToken root = JToken.Parse(json);
                JArray arr = root as JArray;

                if (arr == null && root is JObject)
                {
                    JObject obj = (JObject)root;
                    arr = GetJArray(obj, "$values", "items", "data", "result");
                }

                List<JObject> result = new List<JObject>();
                if (arr != null)
                {
                    foreach (JToken token in arr)
                    {
                        if (token is JObject)
                            result.Add((JObject)token);
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                ActionLogger.Add(sourceName, "Ошибка " + endpoint + ": " + ex.Message);
                return new List<JObject>();
            }
        }

        private async Task<JObject> GetJObjectSafeAsync(HttpClient client, string endpoint)
        {
            try
            {
                HttpResponseMessage response = await client.GetAsync(endpoint);
                if (!response.IsSuccessStatusCode)
                    return null;

                string json = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(json))
                    return null;

                return JObject.Parse(json);
            }
            catch
            {
                return null;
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

                    ActionLogger.Add("Вход", "Сотрудник найма сопоставлен со StudyBD TeacherId=" + matchedStudy.Id + " (" + matchedStudy.GetFullName() + ")");
                    return matchedStudy;
                }

                ActionLogger.Add("Вход", "Авторизован через найм (EmployeeId=" + (hiringTeacher.EmployeeId ?? 0) + ", " + hiringTeacher.GetFullName() + "), но НЕ найден в StudyBD /api/Teacher");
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
                JObject empObj = GetJObject(root, "employee", "data") ?? root;
                JObject userObj = GetJObject(empObj, "user") ?? GetJObject(root, "user") ?? empObj;

                long employeeId = ReadLong(empObj, "employeeId", "id");
                if (employeeId == 0)
                    employeeId = ReadLong(root, "employeeId", "id");

                string firstName = ReadString(userObj, "firstName", "name");
                string lastName = ReadString(userObj, "lastName", "surname");
                string middleName = ReadString(userObj, "middleName", "patronymic");
                string fullName = ReadString(empObj, "fullName", "fio") ?? ReadString(root, "fullName", "fio");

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
                List<StudyTeacherDto> ordered = studyTeachers.OrderByDescending(t => t.EmployeeId.HasValue && t.EmployeeId.Value > 0)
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

        public async Task<List<ScheduleLessonItem>> GetScheduleLessonsAsync()
        {
            Task < List < JObject>> schedulesTask = GetJObjectsSafeAsync(_httpClient, "Расписание", "api/Schedule");
            Task < List < JObject>> linksTask = GetJObjectsSafeAsync(_httpClient, "Расписание", "api/TeacherSubjects");
            Task < List < JObject>> disciplinesTask = GetJObjectsSafeAsync(_httpClient, "Расписание", "api/Disciplines");
            Task < List < JObject>> teachersTask = GetJObjectsSafeAsync(_httpClient, "Расписание", "api/Teacher");
            Task < List < JObject>> groupsTask = GetJObjectsSafeAsync(_httpClient, "Расписание", "api/Group");

            await Task.WhenAll(schedulesTask, linksTask, disciplinesTask, teachersTask, groupsTask);

            List<JObject> rawSchedules = schedulesTask.Result;
            List<JObject> rawLinks = linksTask.Result;
            List<JObject> rawDisciplines = disciplinesTask.Result;
            List<JObject> rawTeachers = teachersTask.Result;
            List<JObject> rawGroups = groupsTask.Result;

            Dictionary<int, StudyDisciplineDto> disciplinesById = ParseDisciplinesMap(rawDisciplines);
            Dictionary<int, StudyTeacherDto> teachersById = ParseTeachersMap(rawTeachers);
            Dictionary<int, StudyGroupDto> groupsById = ParseGroupsMap(rawGroups);
            List<StudyTeacherSubjectDto> links = ParseTeacherSubjectsList(rawLinks, disciplinesById, teachersById, groupsById);
            Dictionary<int, StudyTeacherSubjectDto> linksById = BuildMap(links, x => x.Id);

            ActionLogger.Add("Расписание",
                "Получено из StudyBD: Schedule=" + rawSchedules.Count +
                ", TeacherSubjects=" + links.Count +
                ", Groups=" + groupsById.Count +
                ", Disciplines=" + disciplinesById.Count +
                ", Teachers=" + teachersById.Count);

            if (rawSchedules.Count > 0)
            {
                string keys = string.Join(", ", rawSchedules[0].Properties().Select(p => p.Name));
                ActionLogger.Add("Расписание", "Поля Schedule[0]: " + keys);
            }
            if (rawLinks.Count > 0)
            {
                string keys = string.Join(", ", rawLinks[0].Properties().Select(p => p.Name));
                ActionLogger.Add("Расписание", "Поля TeacherSubjects[0]: " + keys);
            }

            Dictionary<int, JObject> scheduleInfos = new Dictionary<int, JObject>();
            List<int> idsNeedingInfo = new List<int>();
            foreach (JObject sch in rawSchedules)
            {
                int schId = ReadInt(sch, "id", "scheduleId");
                if (schId <= 0)
                    continue;

                bool hasNested =
                    HasNonEmptyArray(sch, "scheduleTeachers", "teachers") ||
                    GetJObject(sch, "teacherSubjects", "teacherSubject") != null ||
                    ReadInt(sch, "teacherSubjectsId", "teacherSubjectId", "teacherId", "disciplinesId", "disciplineId") > 0;

                if (!hasNested)
                    idsNeedingInfo.Add(schId);
            }

            if (idsNeedingInfo.Count > 0)
            {
                ActionLogger.Add("Расписание", "Догружаем детали через /api/Schedule/{id}/info для " + idsNeedingInfo.Count + " пар...");
                using (SemaphoreSlim sem = new SemaphoreSlim(6, 6))
                {
                    List < Task < KeyValuePair < int, JObject>>> infoTasks = new List<Task<KeyValuePair<int, JObject>>>();
                    foreach (int id in idsNeedingInfo)
                    {
                        int capturedId = id;
                        infoTasks.Add(FetchScheduleInfoThrottledAsync(sem, capturedId));
                    }

                    KeyValuePair<int, JObject>[] loaded = await Task.WhenAll(infoTasks);
                    foreach (KeyValuePair<int, JObject> kv in loaded)
                    {
                        if (kv.Value != null)
                            scheduleInfos[kv.Key] = kv.Value;
                    }
                }

                if (scheduleInfos.Count > 0)
                {
                    JObject sampleInfo = scheduleInfos.Values.First();
                    string infoKeys = string.Join(", ", sampleInfo.Properties().Select(p => p.Name));
                    ActionLogger.Add("Расписание", "Поля Schedule/{id}/info: " + infoKeys);
                }
            }

            List<ScheduleLessonItem> result = new List<ScheduleLessonItem>();
            HashSet<int> usedTeacherSubjectIds = new HashSet<int>();

            foreach (JObject rawSch in rawSchedules)
            {
                int scheduleId = ReadInt(rawSch, "id", "scheduleId");
                JObject infoObj = null;
                if (scheduleId > 0)
                    scheduleInfos.TryGetValue(scheduleId, out infoObj);

                JObject sch = infoObj ?? rawSch;
                int numberPair = ReadInt(sch, "numberPair", "pairNumber", "lessonNumber", "pair");
                if (numberPair == 0)
                    numberPair = ReadInt(rawSch, "numberPair", "pairNumber", "lessonNumber", "pair");

                int dayOfWeek = ReadInt(sch, "dayOfWeek", "day", "weekDay");
                if (dayOfWeek == 0)
                    dayOfWeek = ReadInt(rawSch, "dayOfWeek", "day", "weekDay");

                DateTime? date = ReadDateTime(sch, "date", "lessonDate") ?? ReadDateTime(rawSch, "date", "lessonDate");
                string schGroupName = ResolveGroupName(sch, groupsById) ?? ResolveGroupName(rawSch, groupsById);
                StudyDisciplineDto schDisc = ResolveDiscipline(sch, disciplinesById) ?? ResolveDiscipline(rawSch, disciplinesById);

                JArray schTeachers = GetJArray(sch, "scheduleTeachers", "teachers");
                bool addedFromSchedule = false;

                if (schTeachers != null && schTeachers.Count > 0)
                {
                    foreach (JToken token in schTeachers)
                    {
                        JObject stObj = token as JObject;
                        if (stObj == null)
                            continue;

                        int tsId = ReadInt(stObj, "teacherSubjectsId", "teacherSubjectId", "idTeacherSubject");
                        StudyTeacherSubjectDto link = null;

                        JObject nestedTs = GetJObject(stObj, "teacherSubjects", "teacherSubject");
                        if (nestedTs != null)
                            link = ParseTeacherSubject(nestedTs, disciplinesById, teachersById, groupsById);

                        if (link == null && tsId > 0)
                            linksById.TryGetValue(tsId, out link);

                        ScheduleLessonItem item = BuildItemFromAny(
                            scheduleId,
                            numberPair,
                            dayOfWeek,
                            date,
                            link,
                            stObj,
                            schGroupName,
                            schDisc,
                            disciplinesById,
                            teachersById,
                            groupsById);

                        if (item != null)
                        {
                            if (link != null && link.Id > 0)
                                usedTeacherSubjectIds.Add(link.Id);
                            result.Add(item);
                            addedFromSchedule = true;
                        }
                    }
                }

                if (!addedFromSchedule)
                {
                    int tsId = ReadInt(sch, "teacherSubjectsId", "teacherSubjectId", "idTeacherSubject");
                    if (tsId == 0)
                        tsId = ReadInt(rawSch, "teacherSubjectsId", "teacherSubjectId", "idTeacherSubject");

                    StudyTeacherSubjectDto link = null;
                    JObject nestedTs = GetJObject(sch, "teacherSubjects", "teacherSubject") ?? GetJObject(rawSch, "teacherSubjects", "teacherSubject");
                    if (nestedTs != null)
                        link = ParseTeacherSubject(nestedTs, disciplinesById, teachersById, groupsById);
                    if (link == null && tsId > 0)
                        linksById.TryGetValue(tsId, out link);

                    ScheduleLessonItem item = BuildItemFromAny(
                        scheduleId,
                        numberPair,
                        dayOfWeek,
                        date,
                        link,
                        sch,
                        schGroupName,
                        schDisc,
                        disciplinesById,
                        teachersById,
                        groupsById);

                    if (item != null)
                    {
                        if (link != null && link.Id > 0)
                            usedTeacherSubjectIds.Add(link.Id);
                        result.Add(item);
                    }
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

            string teacherIdsLog = string.Join(", ", result.Select(r => r.TeacherId).Distinct().OrderBy(x => x));
            ActionLogger.Add("Расписание", "Собрано пар: " + result.Count + " (TeacherId в парах: [" + teacherIdsLog + "])");

            return result;
        }

        private async Task<KeyValuePair<int, JObject>> FetchScheduleInfoThrottledAsync(SemaphoreSlim sem, int scheduleId)
        {
            await sem.WaitAsync();
            try
            {
                JObject info = await GetJObjectSafeAsync(_httpClient, "api/Schedule/" + scheduleId + "/info");
                return new KeyValuePair<int, JObject>(scheduleId, info);
            }
            finally
            {
                sem.Release();
            }
        }

        private ScheduleLessonItem BuildItemFromAny(
            int scheduleId,
            int numberPair,
            int dayOfWeek,
            DateTime? date,
            StudyTeacherSubjectDto link,
            JObject sourceObj,
            string fallbackGroupName,
            StudyDisciplineDto fallbackDisc,
            Dictionary<int, StudyDisciplineDto> disciplinesById,
            Dictionary<int, StudyTeacherDto> teachersById,
            Dictionary<int, StudyGroupDto> groupsById)
        {
            if (link != null)
            {
                ScheduleLessonItem fromLink = BuildLessonItem(link, scheduleId, numberPair, disciplinesById, teachersById, groupsById);
                fromLink.DayOfWeek = dayOfWeek;
                fromLink.Date = date;
                fromLink.IsFromSchedule = true;

                if (string.IsNullOrWhiteSpace(fromLink.GroupName) && !string.IsNullOrWhiteSpace(fallbackGroupName))
                    fromLink.GroupName = fallbackGroupName;

                if ((string.IsNullOrWhiteSpace(fromLink.DisciplineName) || fromLink.DisciplineName == "Без дисциплины") && fallbackDisc != null)
                {
                    fromLink.DisciplineName = !string.IsNullOrWhiteSpace(fallbackDisc.Name) ? fallbackDisc.Name.Trim() : fromLink.DisciplineName;
                    fromLink.DisciplineCode = !string.IsNullOrWhiteSpace(fallbackDisc.Code) ? fallbackDisc.Code.Trim() : fromLink.DisciplineCode;
                }

                return string.IsNullOrWhiteSpace(fromLink.GroupName) ? null : fromLink;
            }

            string groupName = ResolveGroupName(sourceObj, groupsById) ?? fallbackGroupName;
            if (string.IsNullOrWhiteSpace(groupName))
                return null;

            StudyDisciplineDto disc = ResolveDiscipline(sourceObj, disciplinesById) ?? fallbackDisc;
            StudyTeacherDto teacher = ResolveTeacher(sourceObj, teachersById);
            int teacherId = teacher != null ? teacher.Id : ReadInt(sourceObj, "teacherId", "idTeacher", "id");

            string teacherName = teacher != null && !string.IsNullOrWhiteSpace(teacher.GetFullName())
                ? teacher.GetFullName()
                : (ReadString(sourceObj, "teacherName", "teacherFio", "fullName") ?? "Преподаватель не указан");

            string discName = disc != null && !string.IsNullOrWhiteSpace(disc.Name)
                ? disc.Name.Trim()
                : (ReadString(sourceObj, "disciplineName", "subjectName") ?? "Без дисциплины");

            string discCode = disc != null && !string.IsNullOrWhiteSpace(disc.Code)
                ? disc.Code.Trim()
                : (ReadString(sourceObj, "disciplineCode") ?? "");

            return new ScheduleLessonItem
            {
                ScheduleId = scheduleId,
                NumberPair = numberPair,
                DayOfWeek = dayOfWeek,
                Date = date,
                IsFromSchedule = true,
                TeacherId = teacherId,
                GroupName = groupName.Trim(),
                DisciplineName = discName,
                DisciplineCode = discCode,
                TeacherName = teacherName
            };
        }

        private Dictionary<int, StudyDisciplineDto> ParseDisciplinesMap(List<JObject> items)
        {
            Dictionary<int, StudyDisciplineDto> map = new Dictionary<int, StudyDisciplineDto>();
            foreach (JObject obj in items)
            {
                int id = ReadInt(obj, "id", "disciplineId", "disciplinesId");
                if (id <= 0 || map.ContainsKey(id))
                        continue;

                map[id] = new StudyDisciplineDto
                {
                    Id = id,
                    Name = ReadString(obj, "name", "title", "disciplineName") ?? "",
                    Code = ReadString(obj, "code", "shortName", "index") ?? ""
                };
            }
            return map;
        }

        private Dictionary<int, StudyGroupDto> ParseGroupsMap(List<JObject> items)
        {
            Dictionary<int, StudyGroupDto> map = new Dictionary<int, StudyGroupDto>();
            foreach (JObject obj in items)
            {
                int id = ReadInt(obj, "id", "groupId", "groupsId");
                if (id <= 0 || map.ContainsKey(id))
                    continue;

                map[id] = new StudyGroupDto
                {
                    Id = id,
                    Name = ReadString(obj, "name", "groupName", "title") ?? ""
                };
            }
            return map;
        }

        private Dictionary<int, StudyTeacherDto> ParseTeachersMap(List<JObject> items)
        {
            Dictionary<int, StudyTeacherDto> map = new Dictionary<int, StudyTeacherDto>();
            foreach (JObject obj in items)
            {
                int id = ReadInt(obj, "id", "teacherId");
                if (id <= 0 || map.ContainsKey(id))
                    continue;

                long empId = ReadLong(obj, "employeeId");
                map[id] = new StudyTeacherDto
                {
                    Id = id,
                    EmployeeId = empId > 0 ? (long?)empId : null,
                    FirstName = ReadString(obj, "firstName", "name") ?? "",
                    MiddleName = ReadString(obj, "middleName", "patronymic") ?? "",
                    LastName = ReadString(obj, "lastName", "surname") ?? "",
                    RoleId = ReadInt(obj, "roleId")
                };
            }
            return map;
        }

        private List<StudyTeacherSubjectDto> ParseTeacherSubjectsList(
            List<JObject> items,
            Dictionary<int, StudyDisciplineDto> disciplinesById,
            Dictionary<int, StudyTeacherDto> teachersById,
            Dictionary<int, StudyGroupDto> groupsById)
        {
            List<StudyTeacherSubjectDto> list = new List<StudyTeacherSubjectDto>();
            foreach (JObject obj in items)
            {
                StudyTeacherSubjectDto parsed = ParseTeacherSubject(obj, disciplinesById, teachersById, groupsById);
                if (parsed != null)
                    list.Add(parsed);
            }
            return list;
        }

        private StudyTeacherSubjectDto ParseTeacherSubject(
            JObject obj,
            Dictionary<int, StudyDisciplineDto> disciplinesById,
            Dictionary<int, StudyTeacherDto> teachersById,
            Dictionary<int, StudyGroupDto> groupsById)
        {
            if (obj == null)
                return null;

            StudyDisciplineDto disc = ResolveDiscipline(obj, disciplinesById);
            StudyTeacherDto teacher = ResolveTeacher(obj, teachersById);
            StudyGroupDto group = ResolveGroup(obj, groupsById);

            int discId = ReadInt(obj, "disciplinesId", "disciplineId", "idDiscipline", "subjectId");
            if (discId == 0 && disc != null) discId = disc.Id;

            int teacherId = ReadInt(obj, "teacherId", "teachersId", "idTeacher");
            if (teacherId == 0 && teacher != null) teacherId = teacher.Id;

            int groupId = ReadInt(obj, "groupId", "groupsId", "idGroup");
            if (groupId == 0 && group != null) groupId = group.Id;

            return new StudyTeacherSubjectDto
            {
                Id = ReadInt(obj, "id", "teacherSubjectsId", "teacherSubjectId"),
                DisciplinesId = discId,
                TeacherId = teacherId,
                GroupId = groupId,
                Disciplines = disc,
                Teacher = teacher,
                Group = group
            };
        }

        private StudyGroupDto ResolveGroup(JObject obj, Dictionary<int, StudyGroupDto> groupsById)
        {
            if (obj == null)
                return null;

            JObject nested = GetJObject(obj, "group", "groups");
            if (nested != null)
            {
                int nestedId = ReadInt(nested, "id", "groupId");
                string nestedName = ReadString(nested, "name", "groupName", "title");
                if (!string.IsNullOrWhiteSpace(nestedName))
                    return new StudyGroupDto { Id = nestedId, Name = nestedName };
                if (nestedId > 0 && groupsById.ContainsKey(nestedId))
                    return groupsById[nestedId];
            }

            int groupId = ReadInt(obj, "groupId", "groupsId", "idGroup");
            if (groupId > 0 && groupsById.ContainsKey(groupId))
                return groupsById[groupId];

            string directName = ReadString(obj, "groupName");
            if (!string.IsNullOrWhiteSpace(directName))
                return new StudyGroupDto { Id = groupId, Name = directName };

            return null;
        }

        private string ResolveGroupName(JObject obj, Dictionary<int, StudyGroupDto> groupsById)
        {
            StudyGroupDto group = ResolveGroup(obj, groupsById);
            return group != null && !string.IsNullOrWhiteSpace(group.Name) ? group.Name.Trim() : null;
        }

        private StudyDisciplineDto ResolveDiscipline(JObject obj, Dictionary<int, StudyDisciplineDto> disciplinesById)
        {
            if (obj == null)
                return null;

            JObject nested = GetJObject(obj, "disciplines", "discipline", "subject");
            if (nested != null)
            {
                int nestedId = ReadInt(nested, "id", "disciplineId", "disciplinesId");
                string nestedName = ReadString(nested, "name", "title", "disciplineName");
                string nestedCode = ReadString(nested, "code", "shortName");
                if (!string.IsNullOrWhiteSpace(nestedName))
                    return new StudyDisciplineDto { Id = nestedId, Name = nestedName, Code = nestedCode ?? "" };
                if (nestedId > 0 && disciplinesById.ContainsKey(nestedId))
                    return disciplinesById[nestedId];
            }

            int discId = ReadInt(obj, "disciplinesId", "disciplineId", "idDiscipline", "subjectId");
            if (discId > 0 && disciplinesById.ContainsKey(discId))
                return disciplinesById[discId];

            string directName = ReadString(obj, "disciplineName", "subjectName");
            if (!string.IsNullOrWhiteSpace(directName))
            {
                return new StudyDisciplineDto
                {
                    Id = discId,
                    Name = directName,
                    Code = ReadString(obj, "disciplineCode") ?? ""
                };
            }

            return null;
        }

        private StudyTeacherDto ResolveTeacher(JObject obj, Dictionary<int, StudyTeacherDto> teachersById)
        {
            if (obj == null)
                return null;

            JObject nested = GetJObject(obj, "teacher", "teachers");
            if (nested != null)
            {
                int nestedId = ReadInt(nested, "id", "teacherId");
                string last = ReadString(nested, "lastName", "surname");
                if (!string.IsNullOrWhiteSpace(last))
                {
                    return new StudyTeacherDto
                    {
                        Id = nestedId,
                        FirstName = ReadString(nested, "firstName", "name") ?? "",
                        MiddleName = ReadString(nested, "middleName", "patronymic") ?? "",
                        LastName = last
                    };
                }
                if (nestedId > 0 && teachersById.ContainsKey(nestedId))
                    return teachersById[nestedId]


;
            }

            int teacherId = ReadInt(obj, "teacherId", "teachersId", "idTeacher");
            if (teacherId > 0 && teachersById.ContainsKey(teacherId))
                return teachersById[teacherId];

            string selfLast = ReadString(obj, "lastName");
            int selfId = ReadInt(obj, "id");
            if (!string.IsNullOrWhiteSpace(selfLast))
            {
                return new StudyTeacherDto
                {
                    Id = selfId,
                    FirstName = ReadString(obj, "firstName") ?? "",
                    MiddleName = ReadString(obj, "middleName") ?? "",
                    LastName = selfLast
                };
            }

            return null;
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
                TeacherId = teacher != null && teacher.Id > 0 ? teacher.Id : link.TeacherId,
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
                if (key > 0 && !map.ContainsKey(key))
                    map[key] = item;
            }
            return map;
        }

        private static JObject GetJObject(JObject obj, params string[] keys)
        {
            if (obj == null)
                return null;

            foreach (string key in keys)
            {
                JProperty prop = obj.Properties().FirstOrDefault(p => string.Equals(p.Name, key, StringComparison.OrdinalIgnoreCase));
                if (prop != null && prop.Value is JObject)
                    return (JObject)prop.Value;
            }
            return null;
        }

        private static JArray GetJArray(JObject obj, params string[] keys)
        {
            if (obj == null)
                return null;

            foreach (string key in keys)
            {
                JProperty prop = obj.Properties().FirstOrDefault(p => string.Equals(p.Name, key, StringComparison.OrdinalIgnoreCase));
                if (prop != null && prop.Value is JArray)
                    return (JArray)prop.Value;
            }
            return null;
        }

        private static bool HasNonEmptyArray(JObject obj, params string[] keys)
        {
            JArray arr = GetJArray(obj, keys);
            return arr != null && arr.Count > 0;
        }

        private static string ReadString(JObject obj, params string[] keys)
        {


            if (obj == null)
                return null;

            foreach (string key in keys)
            {
                JProperty prop = obj.Properties().FirstOrDefault(p => string.Equals(p.Name, key, StringComparison.OrdinalIgnoreCase));
                if (prop != null && prop.Value != null && prop.Value.Type != JTokenType.Null && prop.Value.Type != JTokenType.Object && prop.Value.Type != JTokenType.Array)
                {
                    string val = prop.Value.ToString().Trim();
                    if (!string.IsNullOrEmpty(val))
                        return val;
                }
            }
            return null;
        }

        private static int ReadInt(JObject obj, params string[] keys)
        {
            string str = ReadString(obj, keys);
            int parsed;
            return int.TryParse(str, out parsed) ? parsed : 0;
        }

        private static long ReadLong(JObject obj, params string[] keys)
        {
            string str = ReadString(obj, keys);
            long parsed;
            return long.TryParse(str, out parsed) ? parsed : 0;
        }

        private static DateTime? ReadDateTime(JObject obj, params string[] keys)
        {
            string str = ReadString(obj, keys);
            DateTime parsed;
            if (!string.IsNullOrWhiteSpace(str) && DateTime.TryParse(str, out parsed))
                return parsed;
            return null;
        }

        private static string TrimShort(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "";

            string clean = text.Replace("\r", " ").Replace("\n", " ").Trim();
            return clean.Length > 120 ? clean.Substring(0, 120) + "..." : clean;
        }
    }
}