using System.Net.Http;
using System.Text.Json;
using HCI_2025_Project_Template.Models;

namespace HCI_2025_Project_Template.Services;

// Gdje se traži tekst: u naslovu, u sadržaju ili u oba
public enum DocumentSearchScope
{
    Title,
    Content,
    TitleAndContent
}

public class DocumentListService
{
    private readonly HttpClient _httpClient;

    private const string BaseUrl =
        ApiConfig.BaseUrl + "api/documents/";

    public DocumentListService()
    {
        _httpClient = new HttpClient();
        var storage = new CredentialStorageService();
        var savedToken = storage.LoadToken();
        _httpClient.DefaultRequestHeaders.Add(
            "Authorization",
            "Token " + savedToken);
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

    // Vraća jedan dokument po ID-ju (koristi se za otvaranje detalja posle uploada)
    public async Task<Document?> GetDocumentByIdAsync(int documentId)
    {
        var response = await _httpClient.GetAsync($"{BaseUrl}{documentId}/");

        if (!response.IsSuccessStatusCode)
            return null;

        var json = await response.Content.ReadAsStringAsync();

        return JsonSerializer.Deserialize<Document>(
            json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    }

    public async Task<PageResult<Document>> GetPagedDocumentsAsync(
        int page,
        int pageSize,
        string searchQuery = null,
        int? tagId = null,
        int? documentTypeId = null,
        int? correspondentId = null,
        DocumentSearchScope searchScope = DocumentSearchScope.Title)
    {
        try
        {
            // Najnovije dodati dokumenti su prvi, da se novi upload vidi na vrhu
            string url = $"{BaseUrl}?page={page}&page_size={pageSize}&ordering=-added";

            // Dodaj search parametar ako postoji
            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                string encoded = Uri.EscapeDataString(searchQuery);
                url += searchScope switch
                {
                    DocumentSearchScope.Content => $"&content__icontains={encoded}",
                    DocumentSearchScope.TitleAndContent => $"&title_content={encoded}",
                    _ => $"&title__icontains={encoded}"
                };
                Console.WriteLine($"Search query: {searchQuery}");
            }

            // Dodaj filter za tag
            if (tagId.HasValue)
            {
                url += $"&tags__id__in={tagId.Value}";
                Console.WriteLine($"Filter tag ID: {tagId.Value}");
            }

            // Dodaj filter za tip dokumenta
            if (documentTypeId.HasValue)
            {
                url += $"&document_type__id={documentTypeId.Value}";
                Console.WriteLine($"Filter document type ID: {documentTypeId.Value}");
            }

            // Dodaj filter za korespondenta
            if (correspondentId.HasValue)
            {
                url += $"&correspondent__id={correspondentId.Value}";
            }

            Console.WriteLine($"Final URL: {url}");

            var response = await _httpClient.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException(
                    $"API greška: {response.StatusCode}. Detalji: {errorContent}");
            }

            var json = await response.Content.ReadAsStringAsync();

            // Debug: ispišimo JSON da vidimo šta dobijamo
            Console.WriteLine($"API Response: {json.Substring(0, Math.Min(200, json.Length))}...");

            var apiResponse = JsonSerializer.Deserialize<PagedResponse<Document>>(json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (apiResponse == null || apiResponse.Results == null)
            {
                throw new Exception("API je vratio prazan odgovor");
            }

            // ⭐ OVDJE računamo stranice
            int totalPages = (int)Math.Ceiling((double)apiResponse.Count / pageSize);

            return new PageResult<Document>
            {
                Items = apiResponse.Results,
                TotalCount = apiResponse.Count,
                TotalPages = totalPages,
                CurrentPage = page
            };
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"HTTP greška: {ex.Message}");
            throw new Exception(string.Format(LocalizationService.Get("Str_List_CommError"), ex.Message), ex);
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"JSON greška: {ex.Message}");
            throw new Exception(string.Format(LocalizationService.Get("Str_List_ParseError"), ex.Message), ex);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Opšta greška: {ex.Message}");
            throw;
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


