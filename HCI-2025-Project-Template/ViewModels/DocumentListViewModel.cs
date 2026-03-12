using System.Collections.ObjectModel;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Input;
using HCI_2025_Project_Template.Commands;
using HCI_2025_Project_Template.Models;
using HCI_2025_Project_Template.Services;

namespace HCI_2025_Project_Template.ViewModels;

public class DocumentListViewModel : BaseViewModel
{
    private readonly HttpClient _httpClient = new HttpClient();
    private readonly DocumentListService _documentListService;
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

    public DocumentListViewModel(DocumentListService documentListService)
    {
        _documentListService = documentListService;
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

            foreach (var doc in docs.Items)
                PagedDocuments.Add(doc);

            TotalPages = docs.TotalPages;

            // refresh CanExecute dugmadi
            (NextPageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (PreviousPageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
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