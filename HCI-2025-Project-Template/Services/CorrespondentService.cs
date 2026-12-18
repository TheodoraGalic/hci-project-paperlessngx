using System.Net.Http;
using System.Text.Json;
using HCI_2025_Project_Template.Models;

namespace HCI_2025_Project_Template.Services;

public class CorrespondentService
{
    private readonly HttpClient _httpClient;

    private const string BaseUrl =
        ApiConfig.BaseUrl + "api/correspondents/";

    public CorrespondentService()
    {
        _httpClient = new HttpClient();
        var savedToken = new CredentialStorageService().LoadToken();
        _httpClient.DefaultRequestHeaders.Add(
            "Authorization",
            "Token " + savedToken);
    }

    public async Task<List<Correspondent>> GetAllCorrespondentsAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync($"{BaseUrl}?page_size=1000&ordering=name");

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"CorrespondentService: API greška - {response.StatusCode}");
                return new List<Correspondent>();
            }

            var json = await response.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<PagedResponse<Correspondent>>(json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            return data?.Results ?? new List<Correspondent>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"CorrespondentService greška: {ex.Message}");
            return new List<Correspondent>();
        }
    }
}
