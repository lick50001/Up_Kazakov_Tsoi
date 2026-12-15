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

            return await PostAsync<LoginResponse>("api/auth/login", payload);
        }

        public async Task<QrGenerateResponse> GenerateQrAsync(string group, int pair)
        {
            QrGenerateRequest payload = new QrGenerateRequest
            {
                Group = group,
                Pair = pair
            };

            return await PostAsync<QrGenerateResponse>("api/qr/generate", payload);
        }

        public async Task<List<AttendanceRow>>GetAttendanceAsync(string group, int pair)
        {
            string url = $"api/attendance?group={Uri.EscapeDataString(group)}&pair={pair}";
            HttpResponseMessage response = await _client.GetAsync(url);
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