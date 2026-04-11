using System.Collections.ObjectModel;
using System.Net.Http;
using System.Windows.Input;
using HCI_2025_Project_Template.Commands;
using HCI_2025_Project_Template.Models;
using HCI_2025_Project_Template.Services;

namespace HCI_2025_Project_Template.ViewModels;

public class DocumentListViewModel : BaseViewModel
{
    private readonly HttpClient _httpClient = new HttpClient();
    private readonly DocumentListService _documentListService;
    private readonly DocumentTypesService _documentTypesService;
    public ObservableCollection<Document> Documents { get; set; } 
        = new ObservableCollection<Document>();
    public ObservableCollection<Document> PagedDocuments { get; }
        = new ObservableCollection<Document>();
    public ICommand LoadDocumentsCommand { get; }
    public ICommand ToggleViewCommand { get; }

    private int _currentPage = 1;
    private int _pageSize = 10;
    private int _totalPages;

    private bool _isCardView = true;
    private bool _isLoading;

    public DocumentListViewModel(DocumentListService documentListService, DocumentTypesService documentTypesService)
    {
        _documentListService = documentListService;
        _documentTypesService = documentTypesService;

        NextPageCommand =
            new AsyncRelayCommand(NextPage, () => CanGoNext);
        PreviousPageCommand =
            new AsyncRelayCommand(PreviousPage, () => CanGoPrevious);

        _ = LoadDocumentsAsync();
        //ToggleViewCommand = new AsyncRelayCommand(_ => IsCardView = !IsCardView);
    }

    #region Properties

    public int CurrentPage
    {
        get => _currentPage;
        set
        {
            if (_currentPage == value)
                return;

            _currentPage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanGoPrevious));
            OnPropertyChanged(nameof(CanGoNext));

            (NextPageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (PreviousPageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        }
    }

    public int TotalPages
    {
        get => _totalPages;
        set
        {
            _totalPages = value;
            OnPropertyChanged();

            OnPropertyChanged(nameof(CanGoNext));
        }
    }

    public bool CanGoPrevious => CurrentPage > 1;

    public bool CanGoNext => CurrentPage < TotalPages;

    #endregion

    #region Commands

    public ICommand NextPageCommand { get; }
    public ICommand PreviousPageCommand { get; }

    #endregion

    public bool IsCardView
    {
        get => _isCardView;
        set { _isCardView = value; OnPropertyChanged(); }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set { _isLoading = value; OnPropertyChanged(); }
    }

    private async Task LoadDocumentsAsync()
    {
        try
        {
            IsLoading = true;

            var docs = await _documentListService.GetPagedDocumentsAsync(CurrentPage, _pageSize);

            PagedDocuments.Clear();

            if (docs.Items != null && docs.Items.Count > 0)
            {
                foreach (var doc in docs.Items)
                {
                    PagedDocuments.Add(doc);
                }
                TotalPages = docs.TotalPages;
            }
            else
            {
                TotalPages = 1;
                System.Windows.MessageBox.Show(
                    "Nema dostupnih dokumenata ili greška pri učitavanju.",
                    "Informacija",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
            }

            // refresh CanExecute dugmadi
            (NextPageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (PreviousPageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Greška pri učitavanju dokumenata:\n{ex.Message}",
                "Greška",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);

            TotalPages = 1;
        }
        finally
        {
            IsLoading = false;
        }
    }


    // ================= COMMAND METHODS =================

    private async Task NextPage()
    {
        if (CanGoNext)
        {
            CurrentPage++;
            await LoadDocumentsAsync();
        }
    }

    private async Task PreviousPage()
    {
        if (CanGoPrevious)
        {
            CurrentPage--;
            await LoadDocumentsAsync();
        }
    }

}


/*
 * <materialDesign:ProgressBar
    IsIndeterminate="True"
    Visibility="{Binding IsLoading,
        Converter={StaticResource BoolToVisibility}}" />
*/