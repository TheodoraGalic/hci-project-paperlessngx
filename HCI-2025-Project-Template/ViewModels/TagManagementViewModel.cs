using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using HCI_2025_Project_Template.Commands;
using HCI_2025_Project_Template.Models;
using HCI_2025_Project_Template.Services;
using HCI_2025_Project_Template.Views;
using MaterialDesignThemes.Wpf;

namespace HCI_2025_Project_Template.ViewModels;

public class TagManagementViewModel : INotifyPropertyChanged
{
    private readonly TagService _tagService;
    private bool _isLoading;
    private string _newTagName = string.Empty;
    private string _newTagColor = "#2196F3";
    private MatchingAlgorithm _newTagMatching;

    private int _currentPage = 1;
    private int _pageSize = 20;
    private int _totalPages;
    private int _totalTags;

    public ObservableCollection<Tag> Tags { get; } = new ObservableCollection<Tag>();

    public ObservableCollection<string> AvailableColors { get; } = new ObservableCollection<string>
    {
        "#F44336", // Red
        "#E91E63", // Pink
        "#9C27B0", // Purple
        "#673AB7", // Deep Purple
        "#3F51B5", // Indigo
        "#2196F3", // Blue
        "#03A9F4", // Light Blue
        "#00BCD4", // Cyan
        "#009688", // Teal
        "#4CAF50", // Green
        "#8BC34A", // Light Green
        "#CDDC39", // Lime
        "#FFEB3B", // Yellow
        "#FFC107", // Amber
        "#FF9800", // Orange
        "#FF5722", // Deep Orange
        "#795548", // Brown
        "#9E9E9E", // Grey
        "#607D8B"  // Blue Grey
    };

    public ObservableCollection<MatchingAlgorithm> MatchingAlgorithms { get; } = new ObservableCollection<MatchingAlgorithm>
    {
        new MatchingAlgorithm { Id = 0, Name = "None" },
        new MatchingAlgorithm { Id = 1, Name = "Any word" },
        new MatchingAlgorithm { Id = 2, Name = "All words" },
        new MatchingAlgorithm { Id = 3, Name = "Exact match" },
        new MatchingAlgorithm { Id = 4, Name = "Regular expression" },
        new MatchingAlgorithm { Id = 5, Name = "Fuzzy word" },
        new MatchingAlgorithm { Id = 6, Name = "Automatic" }
    };

    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            _isLoading = value;
            OnPropertyChanged();
        }
    }

    public string NewTagName
    {
        get => _newTagName;
        set
        {
            _newTagName = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DuplicateNameMessage));
            (AddTagCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        }
    }

    // Ime koje je server odbio jer već postoji
    private string _rejectedTagName;

    private Tag _lastAddedTag;

    /// <summary>
    /// Tag koji je upravo dodat; u tabeli se označava kao izabran.
    /// </summary>
    public Tag LastAddedTag
    {
        get => _lastAddedTag;
        set
        {
            _lastAddedTag = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Poruka ispod polja za ime kad tag s tim imenom već postoji; null kad je ime slobodno.
    /// </summary>
    public string DuplicateNameMessage
    {
        get
        {
            var name = NewTagName?.Trim();
            if (string.IsNullOrEmpty(name))
                return null;

            bool exists = (_rejectedTagName != null && string.Equals(_rejectedTagName, name, StringComparison.OrdinalIgnoreCase))
                          || Tags.Any(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));

            return exists
                ? string.Format(LocalizationService.Get("Str_Tags_DuplicateName"), name)
                : null;
        }
    }

    public string NewTagColor
    {
        get => _newTagColor;
        set
        {
            _newTagColor = value;
            OnPropertyChanged();
        }
    }

    public MatchingAlgorithm NewTagMatching
    {
        get => _newTagMatching;
        set
        {
            _newTagMatching = value;
            OnPropertyChanged();
        }
    }

    public int CurrentPage
    {
        get => _currentPage;
        set
        {
            if (_currentPage != value)
            {
                _currentPage = value;
                NotificationService.Dismiss();
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanGoPrevious));
                OnPropertyChanged(nameof(CanGoNext));
                _ = LoadTagsAsync();
            }
        }
    }

    public int TotalPages
    {
        get => _totalPages;
        set
        {
            _totalPages = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanGoPrevious));
            OnPropertyChanged(nameof(CanGoNext));
        }
    }

    public int TotalTags
    {
        get => _totalTags;
        set
        {
            _totalTags = value;
            OnPropertyChanged();
        }
    }

    public bool CanGoPrevious => CurrentPage > 1;
    public bool CanGoNext => CurrentPage < TotalPages;

    public ObservableCollection<PageNumberItem> PageNumbersWithSelection { get; } = new ObservableCollection<PageNumberItem>();

    public bool ShowEndDots => TotalPages > 5 && CurrentPage < TotalPages - 2;
    public bool ShowLastPage => TotalPages > 5 && CurrentPage < TotalPages - 1;
    public bool IsLastPageSelected => CurrentPage == TotalPages;

    public ICommand AddTagCommand { get; }
    public ICommand SaveTagCommand { get; }
    public ICommand DeleteTagCommand { get; }
    public ICommand NextPageCommand { get; }
    public ICommand PreviousPageCommand { get; }
    public ICommand GoToPageCommand { get; }

    public TagManagementViewModel(TagService tagService)
    {
        _tagService = tagService;
        _newTagMatching = MatchingAlgorithms[6]; // Default to "Automatic"

        AddTagCommand = new AsyncRelayCommand(AddTag, CanAddTag);
        SaveTagCommand = new AsyncRelayCommand<object>(async (param) =>
        {
            if (param is Tag tag)
            {
                await SaveTag(tag);
            }
        });
        DeleteTagCommand = new AsyncRelayCommand<object>(async (param) =>
        {
            if (param is Tag tag)
            {
                await DeleteTag(tag);
            }
        });
        NextPageCommand = new AsyncRelayCommand(NextPage, () => CanGoNext);
        PreviousPageCommand = new AsyncRelayCommand(PreviousPage, () => CanGoPrevious);
        GoToPageCommand = new AsyncRelayCommand<object>(async (param) =>
        {
            if (param is int page)
            {
                await GoToPage(page);
            }
        });

        _ = LoadTagsAsync();
    }

    private bool CanAddTag()
    {
        return !string.IsNullOrWhiteSpace(NewTagName) && DuplicateNameMessage == null;
    }

    private async Task LoadTagsAsync()
    {
        try
        {
            IsLoading = true;
            Console.WriteLine($"=== UČITAVANJE TAGOVA - Stranica {CurrentPage} ===");

            var result = await _tagService.GetAllTagsAsync(CurrentPage, _pageSize);

            Tags.Clear();
            foreach (var tag in result.Items)
            {
                Tags.Add(tag);
            }

            TotalPages = result.TotalPages;
            TotalTags = result.TotalCount;
            UpdatePageNumbers();

            Console.WriteLine($"✓ Učitano {Tags.Count} tagova (Ukupno: {TotalTags}, Stranica {CurrentPage}/{TotalPages})");

            // Refresh CanExecute
            (NextPageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (PreviousPageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (GoToPageCommand as AsyncRelayCommand<object>)?.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Greška pri učitavanju tagova: {ex.Message}");
            MessageBox.Show(
                string.Format(LocalizationService.Get("Str_Tags_LoadError"), ex.Message),
                LocalizationService.Get("Str_Common_Error"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task NextPage()
    {
        if (CanGoNext)
        {
            CurrentPage++;
        }
    }

    private async Task PreviousPage()
    {
        if (CanGoPrevious)
        {
            CurrentPage--;
        }
    }

    private async Task GoToPage(int page)
    {
        if (page >= 1 && page <= TotalPages && page != CurrentPage)
        {
            CurrentPage = page;
        }
    }

    private void RecalculatePages()
    {
        TotalPages = Math.Max(1, (int)Math.Ceiling((double)TotalTags / _pageSize));
        UpdatePageNumbers();
    }

    private void UpdatePageNumbers()
    {
        PageNumbersWithSelection.Clear();

        if (TotalPages == 0) return;

        int start = Math.Max(1, CurrentPage - 2);
        int end = Math.Min(TotalPages, start + 4);

        if (end - start < 4)
        {
            start = Math.Max(1, end - 4);
        }

        for (int i = start; i <= end && i <= TotalPages; i++)
        {
            PageNumbersWithSelection.Add(new PageNumberItem
            {
                Number = i,
                IsSelected = i == CurrentPage
            });
        }

        OnPropertyChanged(nameof(ShowEndDots));
        OnPropertyChanged(nameof(ShowLastPage));
        OnPropertyChanged(nameof(IsLastPageSelected));
    }

    private async Task AddTag()
    {
        try
        {
            IsLoading = true;
            Console.WriteLine($"=== DODAVANJE TAGA: {NewTagName} ===");

            var newTag = new Tag
            {
                Name = NewTagName,
                Color = NewTagColor,
                MatchingAlgorithmId = NewTagMatching.Id,
                DocumentCount = 0
            };

            var createdTag = await _tagService.CreateTagAsync(newTag);

            if (createdTag != null)
            {
                // Novi tag na vrhu tabele, da se odmah vidi
                Tags.Insert(0, createdTag);
                LastAddedTag = createdTag;

                // Ukupan broj tagova i broj stranica
                TotalTags++;
                RecalculatePages();
                if (Tags.Count > _pageSize)
                {
                    Tags.RemoveAt(Tags.Count - 1); // poslednji ide na sljedeću stranicu
                }

                // Clear form
                NewTagName = string.Empty;
                NewTagColor = "#2196F3";
                NewTagMatching = MatchingAlgorithms[6]; // Automatic

                Console.WriteLine($"✓ Tag '{createdTag.Name}' uspješno dodat");

                // Obavještenje u dnu prozora umjesto iskačućeg prozora
                NotificationService.Show(
                    string.Format(LocalizationService.Get("Str_Tags_Created"), createdTag.Name));
            }
        }
        catch (DuplicateTagException dupEx)
        {
            // Prikaži poruku ispod polja, bez iskačućeg prozora
            Console.WriteLine($"✗ Tag sa imenom '{dupEx.TagName}' već postoji");
            _rejectedTagName = dupEx.TagName;
            OnPropertyChanged(nameof(DuplicateNameMessage));
            (AddTagCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Greška pri dodavanju taga: {ex.Message}");
            MessageBox.Show(
                string.Format(LocalizationService.Get("Str_Tags_CreateError"), ex.Message),
                LocalizationService.Get("Str_Common_Error"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task SaveTag(Tag tag)
    {
        try
        {
            IsLoading = true;
            Console.WriteLine($"=== AŽURIRANJE TAGA: {tag.Name} ===");

            var updatedTag = await _tagService.UpdateTagAsync(tag);

            if (updatedTag != null)
            {
                Console.WriteLine($"✓ Tag '{tag.Name}' uspješno ažuriran");

                MessageBox.Show(
                    string.Format(LocalizationService.Get("Str_Tags_Updated"), tag.Name),
                    LocalizationService.Get("Str_Common_Success"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Greška pri ažuriranju taga: {ex.Message}");
            MessageBox.Show(
                string.Format(LocalizationService.Get("Str_Tags_UpdateError"), ex.Message),
                LocalizationService.Get("Str_Common_Error"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task DeleteTag(Tag tag)
    {
        try
        {
            var dialog = new TagDeleteDialog(
                LocalizationService.Get("Str_Tags_DeleteConfirmTitle"),
                string.Format(LocalizationService.Get("Str_Tags_DeleteConfirm"), tag.Name, tag.DocumentCount));

            var confirmed = (await DialogHost.Show(dialog, TagDeleteDialog.DialogIdentifier)) is true;

            if (confirmed)
            {
                IsLoading = true;
                Console.WriteLine($"=== BRISANJE TAGA: {tag.Name} ===");

                var success = await _tagService.DeleteTagAsync(tag.Id);

                if (success)
                {
                    TotalTags--;
                    RecalculatePages();

                    if (CurrentPage > TotalPages)
                        CurrentPage = TotalPages; // setter sam učitava stranicu
                    else
                        await LoadTagsAsync();
                    Console.WriteLine($"✓ Tag '{tag.Name}' uspješno obrisan");

                    // Obavještenje u dnu prozora umjesto iskačućeg prozora
                    NotificationService.Show(
                        string.Format(LocalizationService.Get("Str_Tags_Deleted"), tag.Name));
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Greška pri brisanju taga: {ex.Message}");
            MessageBox.Show(
                string.Format(LocalizationService.Get("Str_Tags_DeleteError"), ex.Message),
                LocalizationService.Get("Str_Common_Error"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
