using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using AttendanceDesktop.Models;
using Newtonsoft.Json;

namespace AttendanceDesktop.Context
{
    public class EmployeeIntegrationContext
    {
        private static readonly HttpClient _client = new HttpClient();

        public async Task<List<EmployeeDto>>GetByPositionAsync(string position = "Преподаватель")
        {
            string integrationUrl = ApiConfig.IntegrationUrl.TrimEnd('/');
            string url = integrationUrl + "/api/integration/employees/by-position?position=" + Uri.EscapeDataString(position);

            HttpResponseMessage response = await _client.GetAsync(url);
            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<List<EmployeeDto>>(json) ?? new List<EmployeeDto>();
        }
    }
}