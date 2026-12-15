using System;
using System.Collections.Generic;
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
    }
}