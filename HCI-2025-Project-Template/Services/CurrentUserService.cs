using System.Net.Http;
using System.Text.Json;

namespace HCI_2025_Project_Template.Services;

// Vraća korisničko ime prijavljenog korisnika (Paperless: api/ui_settings/ -> user.username).
public class CurrentUserService
{
    public async Task<string?> GetUsernameAsync()
    {
        try
        {
            var token = SessionManager.Token ?? new CredentialStorageService().LoadToken();

            using var client = new HttpClient();
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Add("Authorization", "Token " + token);
            }

            var json = await client.GetStringAsync($"{ApiConfig.BaseUrl}api/ui_settings/");

            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("user", out var user) &&
                user.TryGetProperty("username", out var username))
            {
                return username.GetString();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Greška pri učitavanju korisnika: {ex.Message}");
        }

        return null;
    }
}
