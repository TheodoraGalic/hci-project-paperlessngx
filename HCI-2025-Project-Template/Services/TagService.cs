using HCI_2025_Project_Template.Models;
using System.Net.Http;
using System.Text.Json;

namespace HCI_2025_Project_Template.Services;

public class TagService
{
    private readonly HttpClient _httpClient;
    private const string BaseUrl = "http://paperless-etfbl.duckdns.org:8000/api/tags/";
    private static Dictionary<int, Tag> _tagCache = new Dictionary<int, Tag>();

    public TagService()
    {
        _httpClient = new HttpClient();
        var storage = new CredentialStorageService();
        var savedToken = storage.LoadToken();
        _httpClient.DefaultRequestHeaders.Add("Authorization", "Token " + savedToken);
    }

    public async Task<List<Tag>> GetAllTagsAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync($"{BaseUrl}?page_size=1000");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<PagedResponse<Tag>>(json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (data?.Results != null)
            {
                // Keširaj tagove
                foreach (var tag in data.Results)
                {
                    if (tag.Id > 0)
                    {
                        _tagCache[tag.Id] = tag;
                    }
                }
                return data.Results;
            }

            return new List<Tag>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Greška pri učitavanju tagova: {ex.Message}");
            return new List<Tag>();
        }
    }

    public async Task<Tag> GetTagByIdAsync(int id)
    {
        // Provjeri keš
        if (_tagCache.ContainsKey(id))
        {
            return _tagCache[id];
        }

        try
        {
            var response = await _httpClient.GetAsync($"{BaseUrl}{id}/");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var tag = JsonSerializer.Deserialize<Tag>(json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (tag != null && tag.Id > 0)
            {
                _tagCache[tag.Id] = tag;
            }

            return tag;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Greška pri učitavanju taga {id}: {ex.Message}");
            return null;
        }
    }

    public Tag GetTagFromCache(int id)
    {
        return _tagCache.ContainsKey(id) ? _tagCache[id] : null;
    }
}

