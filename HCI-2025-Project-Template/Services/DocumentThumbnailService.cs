using System.IO;
using System.Net.Http;
using System.Windows.Media.Imaging;

namespace HCI_2025_Project_Template.Services;

// Preuzima sliku prve stranice dokumenta (Paperless: api/documents/{id}/thumb/).
// Zahtjev mora imati token, pa se ne može koristiti direktno kao URL u Image kontroli.
public class DocumentThumbnailService
{
    private readonly HttpClient _httpClient;
    private readonly Dictionary<int, BitmapImage> _cache = new();

    public DocumentThumbnailService()
    {
        _httpClient = new HttpClient();
        var storage = new CredentialStorageService();
        _httpClient.DefaultRequestHeaders.Add(
            "Authorization",
            "Token " + storage.LoadToken());
    }

    public async Task<BitmapImage> GetThumbnailAsync(int documentId)
    {
        if (_cache.TryGetValue(documentId, out var cached))
        {
            return cached;
        }

        try
        {
            var url = $"{ApiConfig.BaseUrl}api/documents/{documentId}/thumb/";
            var bytes = await _httpClient.GetByteArrayAsync(url);

            var image = new BitmapImage();
            using (var stream = new MemoryStream(bytes))
            {
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
            }
            image.Freeze();

            _cache[documentId] = image;
            return image;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Greška pri učitavanju slike dokumenta {documentId}: {ex.Message}");
            return null;
        }
    }
}
