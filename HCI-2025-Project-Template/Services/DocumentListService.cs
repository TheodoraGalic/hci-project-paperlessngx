using System.Net.Http;
using System.Text.Json;
using HCI_2025_Project_Template.Models;

namespace HCI_2025_Project_Template.Services;

public class DocumentListService
{
    private readonly HttpClient _httpClient;

    private const string BaseUrl =
        "http://paperless-etfbl.duckdns.org:8000/api/documents/";

    public DocumentListService()
    {
        _httpClient = new HttpClient();
        var storage = new CredentialStorageService();
        var savedToken = storage.LoadToken();
        _httpClient.DefaultRequestHeaders.Add(
            "Authorization",
            "Token "+savedToken);
    }

    public async Task<List<Document>> GetAllDocumentsAsync()
    {
        var response = await _httpClient.GetAsync(BaseUrl);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        var data = JsonSerializer.Deserialize<PagedResponse<Document>>(
            json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

        return data?.Results ?? new List<Document>();
    }

    public async Task<PageResult<Document>> GetPagedDocumentsAsync(int page, int pageSize)
    {
        try
        {
            string url =
            $"{BaseUrl}?page={page}&page_size={pageSize}";

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
        
            var apiResponse =
                JsonSerializer.Deserialize<PagedResponse<Document>>(json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

            // ⭐ OVDJE računamo stranice
            int totalPages =
                (int)Math.Ceiling((double)apiResponse.Count / pageSize);

            return new PageResult<Document>
            {
                Items = apiResponse.Results,
                TotalCount = apiResponse.Count,
                TotalPages = totalPages,
                CurrentPage = page
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);

            return new PageResult<Document>
            {
                Items = new List<Document>(),
                TotalCount = 0,
                TotalPages = 0,
                CurrentPage = page
            };
        }
    }

    /*
    public async Task<List<Document>> GetPagedDocumentsAsync(int page, int pageSize)
    {
        string url =
            $"{BaseUrl}?page={page}&page_size={pageSize}";

        var response = await _httpClient.GetAsync(url);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        var data = JsonSerializer.Deserialize<PagedResponse<Document>>(
            json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

        return data?.Results ?? new List<Document>();
    }*/
}


