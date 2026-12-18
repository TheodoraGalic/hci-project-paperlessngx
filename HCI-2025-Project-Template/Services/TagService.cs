using System.Net.Http;
using System.Text.Json;
using HCI_2025_Project_Template.Models;

namespace HCI_2025_Project_Template.Services;

/// <summary>
/// Greška kada tag sa istim imenom već postoji.
/// </summary>
public class DuplicateTagException : Exception
{
    public string TagName { get; }

    public DuplicateTagException(string tagName)
        : base(tagName)
    {
        TagName = tagName;
    }
}

public class TagService
{
    private readonly HttpClient _httpClient;
    private const string BaseUrl = ApiConfig.BaseUrl + "api/tags/";
    private static Dictionary<int, Tag> _tagCache = new Dictionary<int, Tag>();

    public TagService()
    {
        _httpClient = new HttpClient();
        var storage = new CredentialStorageService();
        var savedToken = storage.LoadToken();
        _httpClient.DefaultRequestHeaders.Add("Authorization", "Token " + savedToken);
    }

    public async Task<PageResult<Tag>> GetAllTagsAsync(int page = 1, int pageSize = 10)
    {
        try
        {
            string url = $"{BaseUrl}?page={page}&page_size={pageSize}";
            Console.WriteLine($"TagService: Šaljem zahtjev na {url}");

            var response = await _httpClient.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"TagService: API greška - {response.StatusCode}");
                return new PageResult<Tag>
                {
                    Items = new List<Tag>(),
                    TotalCount = 0,
                    TotalPages = 0,
                    CurrentPage = page
                };
            }

            var json = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"TagService: Primljen JSON ({json.Length} karaktera)");

            var data = JsonSerializer.Deserialize<PagedResponse<Tag>>(json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (data?.Results != null)
            {
                Console.WriteLine($"TagService: Deserijalizovano {data.Results.Count} tagova");

                // Keširaj tagove
                foreach (var tag in data.Results)
                {
                    if (tag.Id > 0)
                    {
                        _tagCache[tag.Id] = tag;
                        Console.WriteLine($"  → Tag #{tag.Id}: {tag.Name} ({tag.Color})");
                    }
                }

                Console.WriteLine($"TagService: Keširano {_tagCache.Count} tagova");

                // Računaj broj stranica
                int totalPages = (int)Math.Ceiling((double)data.Count / pageSize);

                return new PageResult<Tag>
                {
                    Items = data.Results,
                    TotalCount = data.Count,
                    TotalPages = totalPages,
                    CurrentPage = page
                };
            }

            Console.WriteLine("TagService: API vratio null Results");
            return new PageResult<Tag>
            {
                Items = new List<Tag>(),
                TotalCount = 0,
                TotalPages = 0,
                CurrentPage = page
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"TagService greška: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            return new PageResult<Tag>
            {
                Items = new List<Tag>(),
                TotalCount = 0,
                TotalPages = 0,
                CurrentPage = page
            };
        }
    }

    // Helper metoda za učitavanje svih tagova (bez paginacije)
    public async Task<List<Tag>> GetAllTagsListAsync()
    {
        var result = await GetAllTagsAsync(1, 10);
        return result.Items;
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

    public async Task<Tag> CreateTagAsync(Tag tag)
    {
        try
        {
            Console.WriteLine($"TagService: Kreiram tag '{tag.Name}'");

            var json = JsonSerializer.Serialize(new
            {
                name = tag.Name,
                color = tag.Color,
                matching_algorithm = tag.MatchingAlgorithmId,
                text_color = tag.TextColor ?? "#FFFFFF"
            });

            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(BaseUrl, content);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();

                // Server vraća BadRequest kad tag sa istim imenom već postoji
                if (response.StatusCode == System.Net.HttpStatusCode.BadRequest
                    && errorContent.Contains("unique", StringComparison.OrdinalIgnoreCase))
                {
                    throw new DuplicateTagException(tag.Name);
                }

                throw new Exception(string.Format(LocalizationService.Get("Str_Tags_ApiError"), response.StatusCode, errorContent));
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var createdTag = JsonSerializer.Deserialize<Tag>(responseJson,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (createdTag != null && createdTag.Id > 0)
            {
                _tagCache[createdTag.Id] = createdTag;
            }

            return createdTag;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Greška pri kreiranju taga: {ex.Message}");
            throw;
        }
    }

    public async Task<Tag> UpdateTagAsync(Tag tag)
    {
        try
        {
            Console.WriteLine($"TagService: Ažuriram tag '{tag.Name}' (ID: {tag.Id})");

            var json = JsonSerializer.Serialize(new
            {
                name = tag.Name,
                color = tag.Color,
                matching_algorithm = tag.MatchingAlgorithmId,
                text_color = tag.TextColor ?? "#FFFFFF"
            });

            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync($"{BaseUrl}{tag.Id}/", content);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new Exception(string.Format(LocalizationService.Get("Str_Tags_ApiError"), response.StatusCode, errorContent));
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var updatedTag = JsonSerializer.Deserialize<Tag>(responseJson,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (updatedTag != null && updatedTag.Id > 0)
            {
                _tagCache[updatedTag.Id] = updatedTag;
            }

            return updatedTag;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Greška pri ažuriranju taga: {ex.Message}");
            throw;
        }
    }

    public async Task<bool> DeleteTagAsync(int tagId)
    {
        try
        {
            Console.WriteLine($"TagService: Brišem tag ID: {tagId}");

            var response = await _httpClient.DeleteAsync($"{BaseUrl}{tagId}/");

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new Exception(string.Format(LocalizationService.Get("Str_Tags_ApiError"), response.StatusCode, errorContent));
            }

            // Ukloni iz keša
            if (_tagCache.ContainsKey(tagId))
            {
                _tagCache.Remove(tagId);
            }

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Greška pri brisanju taga: {ex.Message}");
            throw;
        }
    }
}
