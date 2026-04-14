using HCI_2025_Project_Template.Models;
using System.Net.Http;
using System.Text.Json;

namespace HCI_2025_Project_Template.Services;

public class DocumentTypesService
{
    private readonly HttpClient _httpClient;
    private const string BaseUrl =
        "http://paperless-etfbl.duckdns.org:8000/api/document_types/";

    public DocumentTypesService()
    {
        _httpClient = new HttpClient();
        var storage = new CredentialStorageService();
        var savedToken = storage.LoadToken();
        _httpClient.DefaultRequestHeaders.Add(
            "Authorization",
            "Token " + savedToken);
    }

    public async Task<DocumentType> GetDocumentTypeByIdAsync(int id)
    {
        try
        {
            var storage = new CredentialStorageService();
            var savedToken = storage.LoadToken();
            _httpClient.DefaultRequestHeaders.Add(
                "Authorization",
                "Token " + savedToken);

            string url = $"{BaseUrl}/{id}/";

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();

            var documentType = JsonSerializer.Deserialize<DocumentType>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            return documentType;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            throw;
        }
    }

    public async Task<List<DocumentType>> GetAllDocumentTypesAsync()
    {
        try
        {
            Console.WriteLine("DocumentTypesService: Učitavam sve tipove...");
            var response = await _httpClient.GetAsync($"{BaseUrl}?page_size=1000");

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"DocumentTypesService: API greška - {response.StatusCode}");
                return new List<DocumentType>();
            }

            var json = await response.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<PagedResponse<DocumentType>>(json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (data?.Results != null)
            {
                Console.WriteLine($"DocumentTypesService: Učitano {data.Results.Count} tipova");
                return data.Results;
            }

            return new List<DocumentType>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DocumentTypesService greška: {ex.Message}");
            return new List<DocumentType>();
        }
    }
}
