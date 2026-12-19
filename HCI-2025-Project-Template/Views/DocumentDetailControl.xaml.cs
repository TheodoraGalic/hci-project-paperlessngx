using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Windows;
using System.Windows.Controls;
using HCI_2025_Project_Template.Services;
using HCI_2025_Project_Template.ViewModels;
using PdfiumViewer;

namespace HCI_2025_Project_Template.Views
{
    public partial class DocumentDetailControl : UserControl
    {
        private PdfViewer? _pdfViewer;
        private readonly HttpClient _httpClient = new HttpClient();

        public DocumentDetailControl()
        {
            InitializeComponent();

            try
            {
                // PdfViewer je Windows Forms kontrola, pa ide u WindowsFormsHost
                _pdfViewer = new PdfViewer { Dock = System.Windows.Forms.DockStyle.Fill };
                PdfHost.Child = _pdfViewer;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Greška pri kreiranju PdfViewer-a: {ex}");
                ShowError(LocalizationService.Get("Str_Detail_PdfViewerFailed"));
            }

            DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is not DocumentDetailViewModel viewModel) return;

            viewModel.PropertyChanged += async (s, args) =>
            {
                if (args.PropertyName == nameof(DocumentDetailViewModel.PdfUrl) &&
                    !string.IsNullOrEmpty(viewModel.PdfUrl))
                {
                    await LoadPdfAsync(viewModel, viewModel.PdfUrl);
                }
            };
        }

        private async System.Threading.Tasks.Task LoadPdfAsync(DocumentDetailViewModel viewModel, string pdfUrl)
        {
            if (_pdfViewer == null) return;

            viewModel.IsLoadingPreview = true;
            PdfHost.Visibility = Visibility.Collapsed;
            TxtViewer.Visibility = Visibility.Collapsed;
            PreviewErrorPanel.Visibility = Visibility.Collapsed;

            var success = false;
            var isText = false;

            try
            {
                // Server traži token i za preview (bez njega vraća 401/403)
                var token = SessionManager.Token ?? new CredentialStorageService().LoadToken();

                using var request = new HttpRequestMessage(HttpMethod.Get, pdfUrl);
                if (!string.IsNullOrEmpty(token))
                    request.Headers.Authorization = new AuthenticationHeaderValue("Token", token);

                using var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    ShowError(string.Format(LocalizationService.Get("Str_Detail_ServerNoDocument"), (int)response.StatusCode));
                    return;
                }

                var fileBytes = await response.Content.ReadAsByteArrayAsync();

                if (IsTextDocument(viewModel))
                {
                    // .txt dokument prikazujemo kao tekst, bez PDF prikaza
                    TxtViewer.Text = System.Text.Encoding.UTF8.GetString(fileBytes);
                    TxtViewer.Visibility = Visibility.Visible;
                    isText = true;
                    success = true;
                    return;
                }

                // Stream mora ostati otvoren dok se dokument prikazuje
                var document = PdfDocument.Load(new MemoryStream(fileBytes));
                _pdfViewer.Document?.Dispose();
                _pdfViewer.Document = document;
                success = true;
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"Preview HTTP greška: {ex}");
                ShowError(LocalizationService.Get("Str_Detail_CannotConnect"));
            }
            catch (DllNotFoundException ex)
            {
                Console.WriteLine($"Nedostaje pdfium.dll: {ex}");
                ShowError(LocalizationService.Get("Str_Detail_MissingPdfium"));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Preview greška: {ex}");
                ShowError(string.Format(LocalizationService.Get("Str_Detail_CannotShow"), ex.Message));
            }
            finally
            {
                viewModel.IsLoadingPreview = false;
                if (success && !isText)
                    PdfHost.Visibility = Visibility.Visible;
            }
        }

        private static bool IsTextDocument(DocumentDetailViewModel viewModel) =>
            viewModel.Document?.OriginalFileName?.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) == true;

        private void ShowError(string message)
        {
            PreviewErrorText.Text = message;
            PreviewErrorPanel.Visibility = Visibility.Visible;
            PdfHost.Visibility = Visibility.Collapsed;
            TxtViewer.Visibility = Visibility.Collapsed;
        }
    }
}