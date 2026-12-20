using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;

namespace HCI_2025_Project_Template.Services;

public class DocumentUploadService
{
    private readonly HttpClient _httpClient = new HttpClient();
    private const string UploadUrl = ApiConfig.BaseUrl + "api/documents/post_document/";
    private const string TasksUrl = ApiConfig.BaseUrl + "api/tasks/";
    private const string DocumentsUrl = ApiConfig.BaseUrl + "api/documents/";
    private const int MaxFailedTaskChecks = 3;

    public DocumentUploadService()
    {
        var token = new CredentialStorageService().LoadToken();
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Token", token);
    }

    // Šalje fajl i vraća ID zadatka obrade (Paperless ne vraća dokument odmah).
    public async Task<string> UploadAsync(string filePath, string title, int? documentTypeId,
                                          DateTime? created, IEnumerable<int> tagIds,
                                          IProgress<double> progress = null)
    {
        using var form = new MultipartFormDataContent();

        var fileStream = new ProgressStream(File.OpenRead(filePath), progress);
        form.Add(new StreamContent(fileStream), "document", Path.GetFileName(filePath));
        form.Add(new StringContent(title), "title");

        if (documentTypeId.HasValue)
            form.Add(new StringContent(documentTypeId.Value.ToString()), "document_type");

        if (created.HasValue)
            form.Add(new StringContent(created.Value.ToString("yyyy-MM-dd")), "created");

        foreach (var tagId in tagIds)
            form.Add(new StringContent(tagId.ToString()), "tags");

        var response = await _httpClient.PostAsync(UploadUrl, form);
        var body = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException(string.Format(LocalizationService.Get("Str_Upload_SendFailed"), response.StatusCode, body));

        // Paperless vraća ID kao JSON string, npr. "3f2a..."; skidamo navodnike.
        return body.Trim().Trim('"');
    }

    // Provjerava zadatak obrade dok se ne završi. Ako zadatak nije dostupan, traži dokument po naslovu.
    public async Task<int?> WaitForProcessingAsync(string taskId, string title, DateTime sentAt,
                                                   CancellationToken cancellationToken = default)
    {
        int failedChecks = 0;

        while (true)
        {
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);

            string body;
            try
            {
                var response = await _httpClient.GetAsync(
                    $"{TasksUrl}?task_id={Uri.EscapeDataString(taskId)}", cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    failedChecks++;
                    if (failedChecks >= MaxFailedTaskChecks)
                    {
                        var byTitle = await FindNewDocumentIdAsync(title, sentAt, cancellationToken);
                        if (byTitle.HasValue)
                            return byTitle;
                    }
                    continue;
                }

                body = await response.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (HttpRequestException)
            {
                continue; // server trenutno nije dostupan, pokušaj ponovo
            }

            using var json = JsonDocument.Parse(body);
            var task = GetFirstTask(json.RootElement);
            if (task == null)
                continue;

            var status = task.Value.TryGetProperty("status", out var statusProp) ? statusProp.GetString() : null;

            if (status == "SUCCESS")
                return ReadRelatedDocumentId(task.Value);

            if (status == "FAILURE")
            {
                var reason = task.Value.TryGetProperty("result", out var resultProp)
                    ? resultProp.ToString()
                    : LocalizationService.Get("Str_Upload_UnknownError");
                throw new Exception(string.Format(LocalizationService.Get("Str_Upload_ProcessFailed"), reason));
            }
        }
    }

    // Provjerava da li već postoji dokument sa istim naslovom.
    // Paperless dozvoljava iste naslove, pa se provjera radi u aplikaciji.
    public async Task<bool> TitleExistsAsync(string title, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync(
                $"{DocumentsUrl}?title__iexact={Uri.EscapeDataString(title)}&page_size=1", cancellationToken);

            if (!response.IsSuccessStatusCode)
                return false;

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var json = JsonDocument.Parse(body);

            return json.RootElement.TryGetProperty("count", out var count) && count.GetInt32() > 0;
        }
        catch (HttpRequestException)
        {
            return false; // ako provjera ne uspije, slanje i dalje odlučuje server
        }
    }

    // Traži najnoviji dokument sa tim naslovom koji je dodat posle slanja.
    private async Task<int?> FindNewDocumentIdAsync(string title, DateTime sentAt, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _httpClient.GetAsync(
                $"{DocumentsUrl}?title__iexact={Uri.EscapeDataString(title)}&ordering=-added&page_size=1",
                cancellationToken);

            if (!response.IsSuccessStatusCode)
                return null;

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var json = JsonDocument.Parse(body);

            if (!json.RootElement.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
                return null;

            var doc = results[0];
            if (!doc.TryGetProperty("added", out var addedProp) ||
                !DateTime.TryParse(addedProp.GetString(), out var added) ||
                added < sentAt.AddMinutes(-1)) // dokument mora biti dodat posle slanja (uz malu toleranciju za sat)
                return null;

            return doc.TryGetProperty("id", out var idProp) ? idProp.GetInt32() : null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    private static JsonElement? GetFirstTask(JsonElement root)
    {
        JsonElement list = root.ValueKind == JsonValueKind.Array
            ? root
            : root.TryGetProperty("results", out var results) ? results : default;

        if (list.ValueKind != JsonValueKind.Array || list.GetArrayLength() == 0)
            return null;

        return list[0];
    }

    private static int? ReadRelatedDocumentId(JsonElement task)
    {
        if (!task.TryGetProperty("related_document", out var related))
            return null;

        return related.ValueKind switch
        {
            JsonValueKind.Number => related.GetInt32(),
            JsonValueKind.String when int.TryParse(related.GetString(), out var id) => id,
            _ => null
        };
    }

    // Stream koji javlja koliko je bajtova već poslato (za progress bar).
    private sealed class ProgressStream : Stream
    {
        private readonly Stream _inner;
        private readonly IProgress<double> _progress;
        private long _sent;

        public ProgressStream(Stream inner, IProgress<double> progress)
        {
            _inner = inner;
            _progress = progress;
        }

        public override bool CanRead => _inner.CanRead;
        public override bool CanSeek => _inner.CanSeek;
        public override bool CanWrite => false;
        public override long Length => _inner.Length;
        public override long Position { get => _inner.Position; set => _inner.Position = value; }

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override int Read(byte[] buffer, int offset, int count)
        {
            int read = _inner.Read(buffer, offset, count);
            Report(read);
            return read;
        }

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            int read = await _inner.ReadAsync(buffer, offset, count, cancellationToken);
            Report(read);
            return read;
        }

        private void Report(int read)
        {
            if (read <= 0 || _progress == null || Length <= 0)
                return;

            _sent += read;
            _progress.Report(Math.Min(100.0, 100.0 * _sent / Length));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _inner.Dispose();
            base.Dispose(disposing);
        }
    }
}
