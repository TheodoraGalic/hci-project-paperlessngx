using HCI_2025_Project_Template.Models;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace HCI_2025_Project_Template.Services;

public class AuthService
{
    private readonly ApiClient _apiClient;

    public AuthService(ApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<LoginResponse?> LoginAsync(string username, string password)
    {
        try
        {
            //CSRF cookie
            await _apiClient.Client.GetAsync("api/schema/view/");
            var csrfToken = _apiClient.GetCsrfToken();
            if (string.IsNullOrEmpty(csrfToken))
                throw new Exception(LocalizationService.Get("Str_Auth_NoCsrf"));

            //Body
            var loginData = new
            {
                username,
                password,
                code = csrfToken
            };
            var json = JsonSerializer.Serialize(loginData);
            var request = new HttpRequestMessage(HttpMethod.Post, "api/token/")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            request.Headers.Add("X-CSRFToken", csrfToken);

            //Send
            var response = await _apiClient.Client.SendAsync(request);

            if (!response.IsSuccessStatusCode)
                return null;

            var responseBody = await response.Content.ReadAsStringAsync();

            var result = JsonSerializer.Deserialize<LoginResponse>(
                responseBody,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (result?.Token != null)
            {
                SessionManager.SetToken(result.Token);
                _apiClient.SetAuthToken(result.Token);
            }

            return result;
        }
        catch (HttpRequestException ex)
        {
            //throw new Exception("Server nije dostupan.");
            throw new Exception(string.Format(LocalizationService.Get("Str_Auth_ServerUnavailable"), ex.Message, ex.InnerException?.Message), ex);
        }
    }
}
