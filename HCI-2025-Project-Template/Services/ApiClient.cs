using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace HCI_2025_Project_Template.Services;

public class ApiClient
{
    private readonly CookieContainer _cookies;
    public HttpClient Client { get; }

    public ApiClient()
    {
        _cookies = new CookieContainer();

        var handler = new HttpClientHandler
        {
            CookieContainer = _cookies,
            UseCookies = true
        };

        Client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://paperless-etfbl.duckdns.org:8000/")
        };
    }

    public string? GetCsrfToken()
    {
        var cookies = _cookies.GetCookies(Client.BaseAddress!);
        return cookies["csrftoken"]?.Value;
    }

    public void SetAuthToken(string token)
    {
        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Token", token);
    }
}
