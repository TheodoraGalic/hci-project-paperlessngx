using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using HCI_2025_Project_Template.Commands;
using HCI_2025_Project_Template.Services;

namespace HCI_2025_Project_Template.ViewModels;

public class PendingUploadRow
{
    public string Title { get; init; }
    public string SentAt { get; init; }
    public string Status { get; init; }
    public string Details { get; init; }
    public int? DocumentId { get; init; }
    public bool CanOpen => DocumentId.HasValue;
}

public class PendingPageItem
{
    public int Number { get; init; }
    public bool IsSelected { get; init; }
    public bool IsEllipsis { get; init; }
    public string Label => IsEllipsis ? "..." : Number.ToString();
}

// Puni tabelu „U obradi” iz monitora (dokumenti u obradi i završeni danas), sa paginacijom.
public class PendingUploadsViewModel : INotifyPropertyChanged
{
    private const int PageSize = 10;

    private readonly PendingUploadMonitor _monitor;
    private readonly List<PendingUploadRow> _allRows = new List<PendingUploadRow>();
    private int _currentPage = 1;
    private int _totalPages = 1;
    private bool _showEndDots;
    private bool _showLastPage;

    public event PropertyChangedEventHandler PropertyChanged;

    public ObservableCollection<PendingUploadRow> Rows { get; } = new ObservableCollection<PendingUploadRow>();
    public ObservableCollection<PendingPageItem> PageNumbersWithSelection { get; } = new ObservableCollection<PendingPageItem>();

    public ICommand NextPageCommand { get; }
    public ICommand PreviousPageCommand { get; }
    public ICommand GoToPageCommand { get; }

    public int CurrentPage => _currentPage;
    public int TotalPages => _totalPages;
    public bool CanGoPrevious => _currentPage > 1;
    public bool CanGoNext => _currentPage < _totalPages;
    public bool IsLastPageSelected => _currentPage == _totalPages;
    public bool ShowEndDots => _showEndDots;
    public bool ShowLastPage => _showLastPage;

    public PendingUploadsViewModel(PendingUploadMonitor monitor)
    {
        _monitor = monitor;

        NextPageCommand = new AsyncRelayCommand(() => { SetPage(_currentPage + 1); return Task.CompletedTask; }, () => CanGoNext);
        PreviousPageCommand = new AsyncRelayCommand(() => { SetPage(_currentPage - 1); return Task.CompletedTask; }, () => CanGoPrevious);
        GoToPageCommand = new AsyncRelayCommand<object>(param =>
        {
            if (param is int page)
                SetPage(page);
            return Task.CompletedTask;
        });
    }

    // Učitava stavke iz monitora i prikazuje trenutnu stranicu.
    public void Refresh()
    {
        _allRows.Clear();

        foreach (var item in _monitor.GetVisibleItems())
        {
            _allRows.Add(new PendingUploadRow
            {
                Title = item.Title,
                SentAt = item.SentAt.ToString("dd.MM.yyyy HH:mm"),
                Status = StatusText(item.Status),
                Details = item.Status == PendingUploadStatus.Failed ? item.ErrorMessage : null,
                DocumentId = item.Status == PendingUploadStatus.Processed ? item.DocumentId : null
            });
        }

        _totalPages = Math.Max(1, (int)Math.Ceiling(_allRows.Count / (double)PageSize));
        if (_currentPage > _totalPages)
            _currentPage = _totalPages;

        ApplyPage();
    }

    private void SetPage(int page)
    {
        if (page < 1 || page > _totalPages || page == _currentPage)
            return;

        _currentPage = page;
        ApplyPage();
    }

    private void ApplyPage()
    {
        Rows.Clear();
        foreach (var row in _allRows.Skip((_currentPage - 1) * PageSize).Take(PageSize))
            Rows.Add(row);

        UpdatePageNumbers();

        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        OnPropertyChanged(nameof(IsLastPageSelected));
        OnPropertyChanged(nameof(ShowEndDots));
        OnPropertyChanged(nameof(ShowLastPage));

        (NextPageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (PreviousPageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
    }

    // Isto pravilo kao na listi dokumenata: 1 ... trenutna ... zadnja, ili prvih 5 ... zadnja, ili 1 ... zadnjih 5.
    private void UpdatePageNumbers()
    {
        PageNumbersWithSelection.Clear();

        bool isEndRegion = _totalPages > 5 && _currentPage > 3 && _currentPage >= _totalPages - 3;

        if (_totalPages <= 5)
        {
            for (int i = 1; i <= _totalPages; i++)
                AddPage(i);
        }
        else if (_currentPage <= 3)
        {
            for (int i = 1; i <= 5; i++)
                AddPage(i);
        }
        else if (isEndRegion)
        {
            AddPage(1);
            AddEllipsis();
            for (int i = _totalPages - 4; i <= _totalPages; i++)
                AddPage(i);
        }
        else
        {
            AddPage(1);
            AddEllipsis();
            for (int i = _currentPage - 1; i <= _currentPage + 1; i++)
                AddPage(i);
        }

        _showEndDots = _totalPages > 5 && !isEndRegion;
        _showLastPage = _totalPages > 5 && !isEndRegion;
    }

    private void AddPage(int number)
    {
        PageNumbersWithSelection.Add(new PendingPageItem { Number = number, IsSelected = number == _currentPage });
    }

    private void AddEllipsis()
    {
        PageNumbersWithSelection.Add(new PendingPageItem { IsEllipsis = true });
    }

    private void OnPropertyChanged(string name)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private static string StatusText(PendingUploadStatus status) => status switch
    {
        PendingUploadStatus.Processed => LocalizationService.Get("Str_Pending_Done"),
        PendingUploadStatus.Failed => LocalizationService.Get("Str_Pending_Failed"),
        _ => LocalizationService.Get("Str_Pending_InProgress")
    };
}
