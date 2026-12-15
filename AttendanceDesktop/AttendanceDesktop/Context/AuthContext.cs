using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using AttendanceDesktop.Models;
using Newtonsoft.Json;

namespace AttendanceDesktop.Context
{
    public class AuthContext
    {
        private static readonly HttpClient _client = new HttpClient();

        public async Task<AuthResult> LoginOrganizationAsync(string login, string password)
        {
            string integrationUrl = ApiConfig.IntegrationUrl.TrimEnd('/');
            string url = integrationUrl + "/api/auth/organization/login";

            OrganizationLoginRequest payload = new OrganizationLoginRequest
            {
                Login = login,
                Password = password
            };

            string json = JsonConvert.SerializeObject(payload);
            StringContent content = new StringContent(json, Encoding.UTF8, "application/json");

            HttpResponseMessage response = await _client.PostAsync(url, content);
            string body = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                return new AuthResult
                {
                    IsSuccess = true,
                    ResponseBody = body
                };
            }

            return new AuthResult
            {
                IsSuccess = false,
                ErrorMessage = string.IsNullOrWhiteSpace(body)
                    ? "Неверный логин или пароль."
                    : body
            };
        }
    }
}