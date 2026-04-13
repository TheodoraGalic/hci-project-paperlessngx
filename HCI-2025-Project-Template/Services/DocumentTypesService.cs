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
}
