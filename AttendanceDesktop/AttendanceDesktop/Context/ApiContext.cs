using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using AttendanceDesktop.Models;
using Newtonsoft.Json;

namespace AttendanceDesktop.Context
{
    public class ApiContext
    {
        private const string BaseUrl = "https://9qgkrmv3-7230.euw.devtunnels.ms/";

        private readonly HttpClient _httpClient;

        static ApiContext()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            ServicePointManager.ServerCertificateValidationCallback += (sender, cert, chain, sslPolicyErrors) => true;
        }

        public ApiContext()
        {
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
            };

            _httpClient = new HttpClient(handler)
            {
                BaseAddress = new Uri(BaseUrl),
                Timeout = TimeSpan.FromSeconds(15)
            };
            _httpClient.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
        }

        public void SetToken(string token)
        {
            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }
        }

        public async Task<LoginResponse> LoginAsync(string login, string password)
        {
            var payload = new LoginRequest
            {
                Login = login,
                Password = password
            };

            return await PostAsync<LoginResponse>("api/Auth/teacher/login", payload);
        }

        public async Task<QrGenerateResponse> StartLessonAsync(int idLesson, List<int> studentIds)
        {
            var payload = new
            {
                idLesson = idLesson,
                studentIds = studentIds
            };

            return await PostAsync<QrGenerateResponse>("api/Attendance/start", payload);
        }

        public async Task<List<StudentItemDto>> GetStudentsAsync()
        {
            var response = await _httpClient.GetAsync("api/Students");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var students = JsonConvert.DeserializeObject < List < StudentItemDto>>(json);
            return students ?? new List<StudentItemDto>();
        }

        public async Task SyncStudentsAsync(IEnumerable<int> studentIds)
        {
            var json = JsonConvert.SerializeObject(studentIds.ToList());
            using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
            {
                var response = await _httpClient.PostAsync("api/Students/sync", content);
                response.EnsureSuccessStatusCode();
            }
        }

        public async Task<List<AttendanceRecordDto>> GetLessonAttendanceAsync(int idLesson)
        {
            var response = await _httpClient.GetAsync("api/Attendance/lesson/" + idLesson);
            if (!response.IsSuccessStatusCode)
            {
                string err = await response.Content.ReadAsStringAsync();
                throw new Exception($"HTTP {(int)response.StatusCode}: {err}");
            }

            var json = await response.Content.ReadAsStringAsync();
            var records = JsonConvert.DeserializeObject < List < AttendanceRecordDto>>(json);
            return records ?? new List<AttendanceRecordDto>();
        }

        public async Task UpdateExcuseStatusAsync(int idLesson, int idStudent, int? excuseStatus)
        {
            var payload = new
            {
                idLesson = idLesson,
                idStudent = idStudent,
                excuseStatus = excuseStatus
            };

            string json = JsonConvert.SerializeObject(payload);
            using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
            {
                var request = new HttpRequestMessage(new HttpMethod("PATCH"), "api/Attendance/excuse-status")
                {
                    Content = content
                };

                var response = await _httpClient.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    string err = await response.Content.ReadAsStringAsync();
                    throw new Exception($"HTTP {(int)response.StatusCode}: {err}");
                }
            }
        }

        public async Task RecoverStudentAsync(int idLesson, int idStudent)
        {
            var payload = new
            {
                idLesson = idLesson,
                idStudent = idStudent
            };

            await PostAsync<object>("api/Attendance/recover", payload);
        }

        public class QrCheckResponse
        {
            public string Token { get; set; }
            public DateTime? ExpiresAt { get; set; }
            public int IdTargetStudent { get; set; }
        }

        public async Task<QrCheckResponse> CreateCheckQrAsync(int idLesson, int? idStudent = null, List<int> excludeIds = null)
        {
            string url = "api/Qr/random-check/" + idLesson;
            List<string> queryParams = new List<string>();

            if (idStudent.HasValue)
                queryParams.Add("idStudent=" + idStudent.Value);

            if (excludeIds != null && excludeIds.Count > 0)
                queryParams.Add("excludeIds=" + string.Join(",", excludeIds));

            if (queryParams.Count > 0)
                url += "?" + string.Join("&", queryParams);

            var response = await _httpClient.PostAsync(url, null);

            if (response.StatusCode == HttpStatusCode.NoContent)
                return null;

            if (!response.IsSuccessStatusCode)
            {
                string err = await response.Content.ReadAsStringAsync();
                throw new Exception(string.IsNullOrWhiteSpace(err) ? response.ReasonPhrase : err);
            }

            var json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<QrCheckResponse>(json);
        }

        public async Task FinishCheckAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return;

            await _httpClient.PostAsync("api/Qr/finish-check/" + token, null);
        }

        private async Task<T> PostAsync<T>(string endpoint, object data)
        {
            string json = JsonConvert.SerializeObject(data);
            using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
            {
                var response = await _httpClient.PostAsync(endpoint, content);
                if (!response.IsSuccessStatusCode)
                {
                    string err = await response.Content.ReadAsStringAsync();
                    throw new Exception($"HTTP {(int)response.StatusCode}: {err}");
                }

                string responseJson = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<T>(responseJson);
            }
        }
    }
}