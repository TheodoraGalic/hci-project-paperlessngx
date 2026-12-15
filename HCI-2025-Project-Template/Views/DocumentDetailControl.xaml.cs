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
                ShowError("PDF preglednik se ne može pokrenuti. Koristite dugme \"Otvori u browseru\".");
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
            PreviewErrorPanel.Visibility = Visibility.Collapsed;

            var success = false;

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
                    ShowError($"Server nije vratio dokument (greška {(int)response.StatusCode}). " +
                              "Pokušajte se ponovo prijaviti ili koristite \"Otvori u browseru\".");
                    return;
                }

                var pdfBytes = await response.Content.ReadAsByteArrayAsync();

                // Stream mora ostati otvoren dok se dokument prikazuje
                var document = PdfDocument.Load(new MemoryStream(pdfBytes));
                _pdfViewer.Document?.Dispose();
                _pdfViewer.Document = document;
                success = true;
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"Preview HTTP greška: {ex}");
                ShowError("Ne mogu da se povežem sa serverom. Provjerite internet vezu.");
            }
            catch (DllNotFoundException ex)
            {
                Console.WriteLine($"Nedostaje pdfium.dll: {ex}");
                ShowError("Nedostaje biblioteka za prikaz PDF-a (pdfium.dll). " +
                          "Koristite \"Otvori u browseru\" dok se ne instalira.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Preview greška: {ex}");
                ShowError($"Dokument se ne može prikazati: {ex.Message}");
            }
            finally
            {
                viewModel.IsLoadingPreview = false;
                if (success)
                    PdfHost.Visibility = Visibility.Visible;
            }
        }

        private void ShowError(string message)
        {
            PreviewErrorText.Text = message;
            PreviewErrorPanel.Visibility = Visibility.Visible;
            PdfHost.Visibility = Visibility.Collapsed;
        }
    }
}