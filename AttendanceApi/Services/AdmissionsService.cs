using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AttendanceApi.DTOs;

namespace AttendanceApi.Services;

public class AdmissionsService
{
    private readonly HttpClient _http;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    private const string BaseUrl = "https://r9qndlvs-5080.euw.devtunnels.ms/";
    private const string AdminEmail = "kazakovmisa83@yandex.ru";
    private const string AdminPassword = "misha5001";

    private string? _cachedToken;
    private DateTime _tokenExpiresAt = DateTime.MinValue;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AdmissionsService(HttpClient http)
    {
        _http = http;
        _http.BaseAddress = new Uri(BaseUrl);
        _http.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
    }

    private async Task<string> GetTokenAsync()
    {
        if (!string.IsNullOrEmpty(_cachedToken) && DateTime.UtcNow < _tokenExpiresAt.AddMinutes(-5))
            return _cachedToken;

        await _tokenLock.WaitAsync();
        try
        {
            if (!string.IsNullOrEmpty(_cachedToken) && DateTime.UtcNow < _tokenExpiresAt.AddMinutes(-5))
                return _cachedToken;

            var response = await _http.PostAsJsonAsync("api/Auth/token", new
            {
                email = AdminEmail,
                password = AdminPassword
            });
            response.EnsureSuccessStatusCode();

            var authData = await response.Content.ReadFromJsonAsync<AdmissionsTokenResponse>(JsonOptions)
                           ?? throw new InvalidOperationException("Пустой ответ при авторизации в Admissions.Api");

            _cachedToken = authData.Token;
            _tokenExpiresAt = authData.ExpiresAt.ToUniversalTime();
            return _cachedToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    public async Task<List<ExternalStudentDto>>GetAllStudentsAsync()
    {
        var token = await GetTokenAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/Students");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<ExternalStudentDto>>(JsonOptions) ?? new List<ExternalStudentDto>();
    }

    public async Task<StudentGroupDto?> GetStudentGroupAsync(int studentId)
    {
        var token = await GetTokenAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/Students/{studentId}/group");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _http.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<StudentGroupDto>(JsonOptions);
    }
}