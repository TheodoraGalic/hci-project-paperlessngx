using System.Collections.ObjectModel;
using System.Net.Http;
using System.Windows.Input;
using HCI_2025_Project_Template.Commands;
using HCI_2025_Project_Template.Models;
using HCI_2025_Project_Template.Services;

namespace HCI_2025_Project_Template.ViewModels;

// Stavka u listi za izbor mjesta pretrage (naziv se mijenja sa jezikom)
public class SearchScopeOption
{
    public DocumentSearchScope Scope { get; init; }
    public string Name { get; init; }
}

public class DocumentListViewModel : BaseViewModel
{
    private readonly HttpClient _httpClient = new HttpClient();
    private readonly DocumentListService _documentListService;
    private readonly DocumentTypesService _documentTypesService;
    private readonly TagService _tagService;

    public ObservableCollection<Document> Documents { get; set; }
        = new ObservableCollection<Document>();
    public ObservableCollection<Document> PagedDocuments { get; }
        = new ObservableCollection<Document>();

    private readonly DocumentThumbnailService _thumbnailService = new();
    public ICommand LoadDocumentsCommand { get; }
    public ICommand ToggleViewCommand { get; }

    private int _currentPage = 1;
    private const int TablePageSize = 10;
    private const int CardPageSize = 20; // kartice stane više na ekran
    private int _totalPages;
    private int _totalDocuments;

    private bool _isCardView = true;

    private int PageSize => _isCardView ? CardPageSize : TablePageSize;
    private bool _isLoading;
    private string _searchQuery = string.Empty;
    private string _searchInput = string.Empty;
    private ICommand _applySearchCommand;
    private Document _selectedDocument;

    public Document SelectedDocument
    {
        get => _selectedDocument;
        set
        {
            _selectedDocument = value;
            OnPropertyChanged();

            if (value != null)
            {
                Console.WriteLine($"=== DOKUMENT SELEKTOVAN: {value.Name} ===");
                OnDocumentSelected?.Invoke(value); // ← POZIVA EVENT
            }
        }
    }

    // Otvara detalje dokumenta po ID-ju (npr. posle uploada). Vraća false ako dokument nije pronađen.
    public async Task<bool> OpenDocumentByIdAsync(int documentId)
    {
        var doc = await _documentListService.GetDocumentByIdAsync(documentId);
        if (doc == null)
            return false;

        if (doc.IdDocumentType.HasValue)
        {
            var docType = await _documentTypesService.GetDocumentTypeByIdAsync(doc.IdDocumentType.Value);
            if (docType != null)
                doc.DocumentTypeName = docType.Name;
        }

        foreach (var tagId in doc.TagIds)
        {
            var tag = _tagService.GetTagFromCache(tagId);
            if (tag != null)
                doc.TagObjects.Add(tag);
        }

        // Setter poziva OnDocumentSelected, pa MainWindow prikazuje detalje
        SelectedDocument = doc;
        return true;
    }

    public event Action<Document> OnDocumentSelected;

    // Filter properties
    private Tag _selectedTag = null;
    private DocumentType _selectedDocumentType = null;
    private Correspondent _selectedCorrespondent = null;
    private string _correspondentFilterText = string.Empty;
    private readonly CorrespondentService _correspondentService = new CorrespondentService();
    private string _tagFilterText = string.Empty;
    private string _typeFilterText = string.Empty;

    public ObservableCollection<Tag> AvailableTags { get; } = new ObservableCollection<Tag>();
    public ObservableCollection<DocumentType> AvailableDocumentTypes { get; } = new ObservableCollection<DocumentType>();
    public ObservableCollection<Tag> FilteredTags { get; } = new ObservableCollection<Tag>();

    // Opcije "Prikaži sve" (Id = 0) na vrhu svake liste filtera; znače bez filtera
    private readonly Tag _showAllTags = new Tag { Id = 0, TextColor = "#FFFFFF" };
    private readonly DocumentType _showAllTypes = new DocumentType { Id = 0 };
    private readonly Correspondent _showAllCorrespondents = new Correspondent { Id = 0 };

    public int? TagFilterId => SelectedTag is { Id: > 0 } t ? t.Id : (int?)null;
    public int? DocumentTypeFilterId => SelectedDocumentType is { Id: > 0 } d ? d.Id : (int?)null;
    public int? CorrespondentFilterId => SelectedCorrespondent is { Id: > 0 } c ? c.Id : (int?)null;
    public ObservableCollection<DocumentType> FilteredDocumentTypes { get; } = new ObservableCollection<DocumentType>();
    public ObservableCollection<Correspondent> AvailableCorrespondents { get; } = new ObservableCollection<Correspondent>();
    public ObservableCollection<Correspondent> FilteredCorrespondents { get; } = new ObservableCollection<Correspondent>();

    public string TagFilterText
    {
        get => _tagFilterText;
        set
        {
            if (_tagFilterText != value)
            {
                _tagFilterText = value;
                OnPropertyChanged();
                FilterTags();
            }
        }
    }

    public string TypeFilterText
    {
        get => _typeFilterText;
        set
        {
            if (_typeFilterText != value)
            {
                _typeFilterText = value;
                OnPropertyChanged();
                FilterDocumentTypes();
            }
        }
    }

    public bool CanClearFilters =>
        TagFilterId != null
        || DocumentTypeFilterId != null
        || CorrespondentFilterId != null
        || !string.IsNullOrWhiteSpace(SearchQuery);

    public Tag SelectedTag
    {
        get => _selectedTag;
        set
        {
            if (_selectedTag != value)
            {
                _selectedTag = value;
                OnPropertyChanged(); OnPropertyChanged(nameof(CanClearFilters));
                CurrentPage = 1;
                // Sakrij obavještenje o praznim rezultatima čim se izabere filter
                NotificationService.Queue.Clear();
                _ = LoadDocumentsAsync();
            }
        }
    }

    public DocumentType SelectedDocumentType
    {
        get => _selectedDocumentType;
        set
        {
            if (_selectedDocumentType != value)
            {
                _selectedDocumentType = value;
                OnPropertyChanged(); OnPropertyChanged(nameof(CanClearFilters));
                CurrentPage = 1;
                // Sakrij obavještenje o praznim rezultatima čim se izabere filter
                NotificationService.Queue.Clear();
                _ = LoadDocumentsAsync();
            }
        }
    }

    public string CorrespondentFilterText
    {
        get => _correspondentFilterText;
        set
        {
            if (_correspondentFilterText != value)
            {
                _correspondentFilterText = value;
                OnPropertyChanged();
                FilterCorrespondents();
            }
        }
    }

    public Correspondent SelectedCorrespondent
    {
        get => _selectedCorrespondent;
        set
        {
            if (_selectedCorrespondent != value)
            {
                _selectedCorrespondent = value;
                OnPropertyChanged(); OnPropertyChanged(nameof(CanClearFilters));
                // Sakrij obavještenje o praznim rezultatima čim se izabere filter
                NotificationService.Queue.Clear();
                _ = LoadDocumentsAsync();
            }
        }
    }

    public int TotalDocuments
    {
        get => _totalDocuments;
        set
        {
            _totalDocuments = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Tekst koji korisnik kuca u polju za pretragu. Pretraga se pokreće tek na Enter.
    /// </summary>
    public string SearchInput
    {
        get => _searchInput;
        set
        {
            _searchInput = value;
            OnPropertyChanged();

            // Brisanje teksta (X ili prazno polje) odmah prikazuje sve dokumente
            if (string.IsNullOrWhiteSpace(value) && !string.IsNullOrEmpty(_searchQuery))
            {
                SearchQuery = string.Empty;
            }
        }
    }

    /// <summary>
    /// Komanda za Enter u polju za pretragu.
    /// </summary>
    public ICommand ApplySearchCommand =>
        _applySearchCommand ??= new AsyncRelayCommand(() =>
        {
            SearchQuery = (SearchInput ?? string.Empty).Trim();
            return Task.CompletedTask;
        });

    public ObservableCollection<SearchScopeOption> SearchScopes { get; } = new ObservableCollection<SearchScopeOption>();

    private SearchScopeOption _selectedSearchScope;

    public SearchScopeOption SelectedSearchScope
    {
        get => _selectedSearchScope;
        set
        {
            if (value == null || _selectedSearchScope?.Scope == value.Scope)
            {
                _selectedSearchScope = value;
                OnPropertyChanged();
                return;
            }

            _selectedSearchScope = value;
            OnPropertyChanged();

            // Promjena mjesta pretrage odmah ponavlja pretragu ako nešto stoji u polju
            if (!string.IsNullOrWhiteSpace(SearchQuery))
            {
                CurrentPage = 1;
                _ = LoadDocumentsAsync();
            }
        }
    }

    private DocumentSearchScope CurrentSearchScope => _selectedSearchScope?.Scope ?? DocumentSearchScope.Title;

    private void RebuildSearchScopes()
    {
        var current = CurrentSearchScope;

        SearchScopes.Clear();
        SearchScopes.Add(new SearchScopeOption { Scope = DocumentSearchScope.Title, Name = LocalizationService.Get("Str_List_SearchScopeTitle") });
        SearchScopes.Add(new SearchScopeOption { Scope = DocumentSearchScope.Content, Name = LocalizationService.Get("Str_List_SearchScopeContent") });
        SearchScopes.Add(new SearchScopeOption { Scope = DocumentSearchScope.TitleAndContent, Name = LocalizationService.Get("Str_List_SearchScopeBoth") });

        _selectedSearchScope = SearchScopes.First(o => o.Scope == current);
        OnPropertyChanged(nameof(SelectedSearchScope));
    }

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (_searchQuery != value)
            {
                _searchQuery = value;
                _searchInput = value;
                OnPropertyChanged(nameof(SearchInput));
                OnPropertyChanged(); OnPropertyChanged(nameof(CanClearFilters));
                OnPropertyChanged(nameof(HasSearchResults));

                // Reset na prvu stranicu i pretraži
                CurrentPage = 1;
                _ = LoadDocumentsAsync();
            }
        }
    }

    public DocumentListViewModel(DocumentListService documentListService,
                                  DocumentTypesService documentTypesService,
                                  TagService tagService)
    {
        _documentListService = documentListService;
        _documentTypesService = documentTypesService;
        _tagService = tagService;

        NextPageCommand =
            new AsyncRelayCommand(NextPage, () => CanGoNext);
        PreviousPageCommand =
            new AsyncRelayCommand(PreviousPage, () => CanGoPrevious);
        GoToPageCommand =
            new AsyncRelayCommand<object>(async (param) =>
            {
                if (param is int page)
                {
                    await GoToPage(page);
                }
            });
        ClearSearchCommand = new AsyncRelayCommand<object>(_ =>
        {
            // Prvo prazni tekst u polju (i on može biti neprimijenjen), pa upit
            SearchInput = string.Empty;
            SearchQuery = string.Empty;
            return Task.CompletedTask;
        });
        ClearFiltersCommand = new AsyncRelayCommand<object>(_ =>
        {
            SelectedTag = null;
            SelectedDocumentType = null;
            SelectedCorrespondent = null;
            SearchQuery = string.Empty;
            return Task.CompletedTask;
        });
        ViewDocumentCommand = new AsyncRelayCommand<object>((param) =>
        {
            if (param is Document document)
            {
                SelectedDocument = document;
            }
            return Task.CompletedTask;
        });

        // Osvježi "Prikaži sve" kad se promijeni jezik
        LocalizationService.LanguageChanged += (_, _) =>
        {
            FilterTags();
            FilterDocumentTypes();
            FilterCorrespondents();
            RebuildSearchScopes();
        };
        RebuildSearchScopes();

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            Console.WriteLine("=== INICIJALIZACIJA VIEWMODELA ===");

            // Prvo učitaj tagove
            Console.WriteLine("Učitavam tagove...");
            var tags = await _tagService.GetAllTagsListAsync();
            Console.WriteLine($"✓ Učitano {tags.Count} tagova");

            // Popuni listu tagova za filter
            AvailableTags.Clear();
            foreach (var tag in tags)
            {
                AvailableTags.Add(tag);
            }
            FilterTags(); // Popuni filtrirane tagove

            // Učitaj tipove dokumenata
            Console.WriteLine("Učitavam tipove dokumenata...");
            var types = await _documentTypesService.GetAllDocumentTypesAsync();
            Console.WriteLine($"✓ Učitano {types.Count} tipova");

            // Popuni listu tipova za filter
            AvailableDocumentTypes.Clear();
            foreach (var type in types)
            {
                AvailableDocumentTypes.Add(type);
            }
            FilterDocumentTypes(); // Popuni filtrirane tipove

            // Učitaj korespondente za filter
            var correspondents = await _correspondentService.GetAllCorrespondentsAsync();
            AvailableCorrespondents.Clear();
            foreach (var correspondent in correspondents)
            {
                AvailableCorrespondents.Add(correspondent);
            }
            FilterCorrespondents();

            // Onda učitaj dokumente
            Console.WriteLine("Učitavam dokumente...");
            await LoadDocumentsAsync();
            Console.WriteLine("✓ Inicijalizacija završena");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Greška u inicijalizaciji: {ex.Message}");
            System.Windows.MessageBox.Show(
                string.Format(LocalizationService.Get("Str_List_InitError"), ex.Message),
                LocalizationService.Get("Str_Common_Error"),
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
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
            UpdatePageNumbers();
            NotificationService.Dismiss();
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
    public ICommand GoToPageCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand ClearFiltersCommand { get; }
    public ICommand ViewDocumentCommand { get; }

    #endregion

    public ObservableCollection<int> PageNumbers { get; } = new ObservableCollection<int>();
    public ObservableCollection<PageNumberItem> PageNumbersWithSelection { get; } = new ObservableCollection<PageNumberItem>();

    public bool ShowEndDots => TotalPages > 5 && !IsEndRegion;

    // Na kraju (zadnjih 5 stranica) je zadnja stranica u listi brojeva, pa dugme i tačke nisu potrebni
    private bool IsEndRegion => TotalPages > 5 && CurrentPage > 3 && CurrentPage >= TotalPages - 3;

    public bool ShowLastPage => TotalPages > 5 && !IsEndRegion;

    public bool IsLastPageSelected => CurrentPage == TotalPages;

    public bool HasSearchResults => !string.IsNullOrWhiteSpace(SearchQuery);

    public bool IsCardView
    {
        get => _isCardView;
        set
        {
            if (_isCardView == value)
                return;

            _isCardView = value;
            OnPropertyChanged();

            // Broj dokumenata po stranici zavisi od prikaza, pa se lista učitava ponovo od prve stranice
            CurrentPage = 1;
            _ = LoadDocumentsAsync();
        }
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

            var docs = await _documentListService.GetPagedDocumentsAsync(
                CurrentPage,
                PageSize,
                SearchQuery,
                TagFilterId,
                DocumentTypeFilterId,
                CorrespondentFilterId,
                CurrentSearchScope);

            PagedDocuments.Clear();

            if (docs.Items != null && docs.Items.Count > 0)
            {
                // Učitaj prvu stranicu svakog dokumenta paralelno, prije dodavanja u listu
                var thumbs = await Task.WhenAll(
                    docs.Items.Select(d => _thumbnailService.GetThumbnailAsync(d.Id)));
                for (int i = 0; i < docs.Items.Count; i++)
                {
                    docs.Items[i].Thumbnail = thumbs[i];
                }

                foreach (var doc in docs.Items)
                {
                    Console.WriteLine($"\n=== DOKUMENT: {doc.Name} ===");
                    Console.WriteLine($"ID tipa: {doc.IdDocumentType}");
                    Console.WriteLine($"Broj tagova: {doc.TagIds?.Count ?? 0}");

                    // Učitaj ime tipa dokumenta
                    if (doc.IdDocumentType.HasValue)
                    {
                        try
                        {
                            var docType = await _documentTypesService.GetDocumentTypeByIdAsync(doc.IdDocumentType.Value);
                            if (docType != null)
                            {
                                doc.DocumentTypeName = docType.Name;
                                Console.WriteLine($"✓ Učitan tip: {docType.Name}");
                            }
                            else
                            {
                                Console.WriteLine($"✗ Tip sa ID {doc.IdDocumentType.Value} nije pronađen");
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"✗ Greška pri učitavanju tipa: {ex.Message}");
                        }
                    }

                    // Učitaj tagove
                    if (doc.TagIds != null && doc.TagIds.Count > 0)
                    {
                        Console.WriteLine($"Tag ID-jevi: {string.Join(", ", doc.TagIds)}");

                        foreach (var tagId in doc.TagIds)
                        {
                            var tag = _tagService.GetTagFromCache(tagId);
                            if (tag != null)
                            {
                                doc.TagObjects.Add(tag);
                                Console.WriteLine($"✓ Učitan tag: {tag.Name} ({tag.Color})");
                            }
                            else
                            {
                                Console.WriteLine($"✗ Tag sa ID {tagId} nije u kešu");
                            }
                        }
                    }

                    doc.IsHighlighted = _highlightId.HasValue && doc.Id == _highlightId.Value;
                    PagedDocuments.Add(doc);
                }
                TotalPages = docs.TotalPages;
                TotalDocuments = docs.TotalCount; // ⭐ Postavi ukupan broj dokumenata
                UpdatePageNumbers();
            }
            else
            {
                TotalPages = 1;
                TotalDocuments = 0; // ⭐ Nema dokumenata
                UpdatePageNumbers();

                // Prikaži poruku samo ako nema pretraga
                if (string.IsNullOrWhiteSpace(SearchQuery))
                {
                    // Obavještenje u dnu prozora umjesto iskačućeg prozora
                    NotificationService.Show(LocalizationService.Get("Str_List_NoDocuments"));
                }
            }

            // refresh CanExecute dugmadi
            (NextPageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (PreviousPageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                string.Format(LocalizationService.Get("Str_List_LoadError"), ex.Message),
                LocalizationService.Get("Str_Common_Error"),
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);

            TotalPages = 1;
        }
        finally
        {
            IsLoading = false;
        }
    }


    // Osvježava listu. Ako je prosleđen highlightId, taj dokument se označava.
    public Task RefreshAsync(int? highlightId = null)
    {
        _highlightId = highlightId;
        HighlightMessage = highlightId.HasValue ? LocalizationService.Get("Str_List_DocumentAdded") : string.Empty;
        CurrentPage = 1;
        return LoadDocumentsAsync();
    }

    private int? _highlightId;
    private string _highlightMessage = string.Empty;

    public string HighlightMessage
    {
        get => _highlightMessage;
        set { _highlightMessage = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasHighlightMessage)); }
    }

    public bool HasHighlightMessage => !string.IsNullOrEmpty(HighlightMessage);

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

    private async Task GoToPage(int page)
    {
        if (page > 0 && page <= TotalPages && page != CurrentPage)
        {
            CurrentPage = page;
            await LoadDocumentsAsync();
        }
    }

    private void UpdatePageNumbers()
    {
        PageNumbers.Clear();
        PageNumbersWithSelection.Clear();

        if (TotalPages <= 5)
        {
            // Prikaži sve stranice ako ih ima 5 ili manje
            for (int i = 1; i <= TotalPages; i++)
                AddPageNumber(i);
        }
        else if (CurrentPage <= 3)
        {
            // Na početku: 1 2 3 4 5 … zadnja
            for (int i = 1; i <= 5; i++)
                AddPageNumber(i);
        }
        else if (IsEndRegion)
        {
            // Na kraju: 1 … zadnjih 5 stranica
            AddPageNumber(1);
            AddEllipsis();
            for (int i = TotalPages - 4; i <= TotalPages; i++)
                AddPageNumber(i);
        }
        else
        {
            // U sredini: 1 … trenutna sa susjedima … zadnja
            AddPageNumber(1);
            AddEllipsis();
            for (int i = CurrentPage - 1; i <= CurrentPage + 1; i++)
                AddPageNumber(i);
        }

        OnPropertyChanged(nameof(ShowEndDots));
        OnPropertyChanged(nameof(ShowLastPage));
        OnPropertyChanged(nameof(IsLastPageSelected));
    }

    private void AddPageNumber(int number)
    {
        PageNumbers.Add(number);
        PageNumbersWithSelection.Add(new PageNumberItem
        {
            Number = number,
            IsSelected = number == CurrentPage
        });
    }

    private void AddEllipsis()
    {
        PageNumbersWithSelection.Add(new PageNumberItem { IsEllipsis = true });
    }

    private void FilterTags()
    {
        FilteredTags.Clear();
        _showAllTags.Name = LocalizationService.Get("Str_List_ShowAll");
        FilteredTags.Add(_showAllTags);

        if (string.IsNullOrWhiteSpace(TagFilterText))
        {
            // Prikaži sve tagove
            foreach (var tag in AvailableTags)
            {
                FilteredTags.Add(tag);
            }
        }
        else
        {
            // Filtriraj po tekstu
            var filtered = AvailableTags
                .Where(t => t.Name.Contains(TagFilterText, StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var tag in filtered)
            {
                FilteredTags.Add(tag);
            }
        }
    }

    private void FilterCorrespondents()
    {
        FilteredCorrespondents.Clear();
        _showAllCorrespondents.Name = LocalizationService.Get("Str_List_ShowAll");
        FilteredCorrespondents.Add(_showAllCorrespondents);

        var source = string.IsNullOrWhiteSpace(CorrespondentFilterText)
            ? AvailableCorrespondents
            : AvailableCorrespondents.Where(c =>
                (c.Name ?? string.Empty).Contains(CorrespondentFilterText, StringComparison.OrdinalIgnoreCase));

        foreach (var correspondent in source)
        {
            FilteredCorrespondents.Add(correspondent);
        }
    }

    private void FilterDocumentTypes()
    {
        FilteredDocumentTypes.Clear();
        _showAllTypes.Name = LocalizationService.Get("Str_List_ShowAll");
        FilteredDocumentTypes.Add(_showAllTypes);

        if (string.IsNullOrWhiteSpace(TypeFilterText))
        {
            // Prikaži sve tipove
            foreach (var type in AvailableDocumentTypes)
            {
                FilteredDocumentTypes.Add(type);
            }
        }
        else
        {
            // Filtriraj po tekstu
            var filtered = AvailableDocumentTypes
                .Where(t => t.Name.Contains(TypeFilterText, StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var type in filtered)
            {
                FilteredDocumentTypes.Add(type);
            }
        }
    }

}