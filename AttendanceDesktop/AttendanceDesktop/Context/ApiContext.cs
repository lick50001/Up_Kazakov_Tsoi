using System;
using System.Collections.Generic;
using System.Linq;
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
        private readonly HttpClient _httpClient;

        public ApiContext()
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri("https://9qgkrmv3-7230.euw.devtunnels.ms/") // твой актуальный URL AttendanceApi
            };
            _httpClient.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
        }

        private static readonly HttpClient _client = new HttpClient(new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
        })
        {
            BaseAddress = new Uri("https://localhost:7230/")
        };

        public static void SetToken(string token)
        {
            if (!string.IsNullOrEmpty(token))
            {
                _client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }
        }

        public async Task<LoginResponse> LoginAsync(string login, string password)
        {
            LoginRequest payload = new LoginRequest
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

        public async Task<List<AttendanceRow>>GetAttendanceAsync(int idLesson)
        {
            HttpResponseMessage response = await _client.GetAsync($"api/Attendance/lesson/{idLesson}");
            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<List<AttendanceRow>>(json);
        }

        private async Task<T> PostAsync<T>(string endpoint, object data)
        {
            string json = JsonConvert.SerializeObject(data);
            StringContent content = new StringContent(json, Encoding.UTF8, "application/json");

            HttpResponseMessage response = await _client.PostAsync(endpoint, content);
            response.EnsureSuccessStatusCode();

            string responseJson = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<T>(responseJson);
        }

        public async Task<List<StudentItemDto>>GetStudentsAsync()
        {
            var response = await _httpClient.GetAsync("api/Students");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var students = JsonConvert.DeserializeObject<List<StudentItemDto>>(json);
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

        public async Task<List<AttendanceRecordDto>>GetLessonAttendanceAsync(int idLesson)
        {
            var response = await _httpClient.GetAsync("api/Attendance/lesson/" + idLesson);
            if (!response.IsSuccessStatusCode)
                return new List<AttendanceRecordDto>();

            var json = await response.Content.ReadAsStringAsync();
            var records = JsonConvert.DeserializeObject<List<AttendanceRecordDto>>(json);
            return records ?? new List<AttendanceRecordDto>();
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

            // 204 NoContent — все присутствующие студенты группы уже проверены
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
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
    }
}