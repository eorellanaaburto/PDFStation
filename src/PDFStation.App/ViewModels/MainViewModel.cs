using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using PDFStation.Core.Catalog;
using PDFStation.Services;

namespace PDFStation.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private const string FavoritesTitle = "Favoritos";
    private const int MaxRecent = 8;

    private static readonly HashSet<string> AcceptedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png" };

    private readonly ThemeService _theme;
    private readonly AppSettings _settings;
    private readonly List<ToolCardViewModel> _allCards;
    private readonly List<string> _pendingFiles = new();
    private ToolCategory? _chipCategory;
    private bool _favoritesOnly;

    public MainViewModel(ThemeService theme, AppSettings settings)
    {
        _theme = theme;
        _settings = settings;
        _isSidebarExpanded = settings.SidebarExpanded;
        _allCards = ToolRegistry.Tools.Select(t => new ToolCardViewModel(t)).ToList();

        var favoriteIds = new HashSet<string>(settings.Favorites, StringComparer.OrdinalIgnoreCase);
        foreach (var card in _allCards) card.IsFavorite = favoriteIds.Contains(card.Id);

        NavItems = new ObservableCollection<NavItem>
        {
            new("Inicio", "\uE80F", null, true, "Todas las herramientas"),
            new(FavoritesTitle, "\uE734", null, true, "Herramientas marcadas con ★"),
            new("Recientes", "\uE8B7", null, false, "Use el panel derecho para ver los archivos recientes"),
            new("Crear PDF", "\uE710", ToolCategory.Crear, true, "Herramientas para crear PDF"),
            new("Organizar PDF", "\uE71D", ToolCategory.Organizar, true, "Unir, dividir, rotar y páginas"),
            new("Editor PDF", "\uE8D3", ToolCategory.Editar, true, "Edición de contenido"),
            new("Convertir desde PDF", "\uE8E5", ToolCategory.Convertir, true, "Exportar desde PDF"),
            new("Convertir a PDF", "\uE72A", ToolCategory.Crear, true, "Crear PDF desde otros formatos"),
            new("Compresión", "\uE886", ToolCategory.Optimizar, true, "Optimización de archivos"),
            new("Digitalización", "\uE8F9", null, false, "Requiere escáner (pendiente)"),
            new("OCR", "\uE8E8", ToolCategory.Ocr, true, "Reconocimiento de texto"),
            new("Seguridad", "\uE83D", ToolCategory.Seguridad, true, "Protección y censura"),
            new("Firmas", "\uE70F", ToolCategory.Firmas, true, "Firmas y validación"),
            new("Formularios", "\uE8F3", null, false, "Pendiente de implementación"),
            new("Procesamiento masivo", "\uE8CB", null, false, "Pendiente de implementación"),
            new("Flujos de trabajo", "\uE8EB", ToolCategory.Automatizacion, true, "Automatización"),
            new("Expedientes digitales", "\uE8F1", null, false, "Pendiente de implementación"),
            new("Asistente IA", "\uE735", ToolCategory.InteligenciaArtificial, true, "Herramientas de IA"),
            new("Historial", "\uE81C", null, false, "Pendiente de implementación"),
            new("Configuración", "\uE713", null, false, "Pendiente de implementación")
        };
        _selectedNav = NavItems[0];

        _theme.ThemeChanged += (_, _) =>
        {
            foreach (var c in _allCards) c.RefreshTheme();
            OnPropertyChanged(nameof(SidebarWidth));
        };

        LoadRecent();
        ThemeMode = settings.Theme;
        Rebuild();
    }

    public ObservableCollection<NavItem> NavItems { get; }

    public ObservableCollection<ToolCardViewModel> FilteredCards { get; } = new();

    public ObservableCollection<ToolCardViewModel> FavoriteCards { get; } = new();

    public ObservableCollection<RecentFileItem> RecentFiles { get; } = new();

    public ObservableCollection<JobRecord> Jobs { get; } = new();

    [ObservableProperty] private NavItem? _selectedNav;

    [ObservableProperty] private string _searchText = "";

    [ObservableProperty] private ToolCardViewModel? _selectedCard;

    [ObservableProperty] private WorkspaceViewModel? _workspace;

    [ObservableProperty] private bool _isSidebarExpanded;

    [ObservableProperty] private string _statusMessage = "Listo.";

    [ObservableProperty] private ThemeMode _themeMode;

    public bool IsLightTheme
    {
        get => ThemeMode == ThemeMode.Light;
        set { if (value) ThemeMode = ThemeMode.Light; }
    }

    public bool IsDarkTheme
    {
        get => ThemeMode == ThemeMode.Dark;
        set { if (value) ThemeMode = ThemeMode.Dark; }
    }

    public bool IsSystemTheme
    {
        get => ThemeMode == ThemeMode.System;
        set { if (value) ThemeMode = ThemeMode.System; }
    }

    public bool IsToolCenterVisible => Workspace == null;

    public bool IsWorkspaceVisible => Workspace != null;

    public double SidebarWidth => IsSidebarExpanded ? 236 : 60;

    public bool SearchEmpty => SearchText.Length == 0;

    public bool HasFavorites => FavoriteCards.Count > 0;

    public bool HasRecent => RecentFiles.Count > 0;

    public bool HasJobs => Jobs.Count > 0;

    public bool HasPending => _pendingFiles.Count > 0;

    public string PendingText => _pendingFiles.Count == 0
        ? "o haga clic para seleccionar"
        : $"{_pendingFiles.Count} archivo(s) listos. Elija una herramienta para procesarlos.";

    public string CompletedText => $"Completadas: {Jobs.Count(j => j.Success)}";

    public string ErrorText => $"Errores: {Jobs.Count(j => !j.Success)}";

    public string CountText => $"{FilteredCards.Count} de {_allCards.Count} herramientas";

    public string AvailabilityText
    {
        get
        {
            var available = _allCards.Count(c => c.Tool.IsAvailable);
            return $"Disponibles: {available} de {_allCards.Count}";
        }
    }

    partial void OnSelectedNavChanged(NavItem? value)
    {
        if (value == null) return;
        _favoritesOnly = value.Title == FavoritesTitle;
        if (value.Category is { } category) SetChip(category);
        else if (value.Title == "Inicio") SetChip(null);
        else Rebuild();
    }

    partial void OnSearchTextChanged(string value)
    {
        OnPropertyChanged(nameof(SearchEmpty));
        Rebuild();
    }

    partial void OnIsSidebarExpandedChanged(bool value)
    {
        _settings.SidebarExpanded = value;
        OnPropertyChanged(nameof(SidebarWidth));
    }

    partial void OnThemeModeChanged(ThemeMode value)
    {
        _theme.Apply(value);
        _settings.Theme = value;
        _settings.Save();
        StatusMessage = value switch
        {
            ThemeMode.Light => "Tema blanco activado.",
            ThemeMode.Dark => "Tema negro activado.",
            _ => "Siguiendo el tema de Windows."
        };
        OnPropertyChanged(nameof(IsLightTheme));
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(IsSystemTheme));
    }

    partial void OnSelectedCardChanged(ToolCardViewModel? value)
    {
        if (value == null) return;
        var card = value;
        SelectedCard = null;
        OpenCard(card);
    }

    partial void OnWorkspaceChanged(WorkspaceViewModel? value)
    {
        OnPropertyChanged(nameof(IsToolCenterVisible));
        OnPropertyChanged(nameof(IsWorkspaceVisible));
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    [RelayCommand]
    private void CloseWorkspace() => Workspace = null;

    [RelayCommand]
    private void OpenTool(string? id)
    {
        var card = _allCards.FirstOrDefault(c => c.Id == id);
        if (card != null) OpenCard(card);
    }

    [RelayCommand]
    private void ToggleFavorite(ToolCardViewModel? card)
    {
        if (card == null) return;
        card.IsFavorite = !card.IsFavorite;
        _settings.Favorites = _allCards.Where(c => c.IsFavorite).Select(c => c.Id).ToList();
        _settings.Save();
        Rebuild();
        StatusMessage = card.IsFavorite ? $"{card.Name} añadida a favoritos." : $"{card.Name} quitada de favoritos.";
    }

    [RelayCommand]
    private void BrowseFiles()
    {
        var dialog = new OpenFileDialog
        {
            Multiselect = true,
            Title = "Seleccionar archivos",
            Filter = "PDF e imágenes|*.pdf;*.jpg;*.jpeg;*.png|Todos los archivos|*.*"
        };
        if (dialog.ShowDialog() == true) AddPendingFiles(dialog.FileNames);
    }

    [RelayCommand]
    private void ClearPending()
    {
        _pendingFiles.Clear();
        RefreshPending();
        StatusMessage = "Selección de archivos quitada.";
    }

    [RelayCommand]
    private void OpenRecent(RecentFileItem? item)
    {
        if (item == null) return;
        if (!File.Exists(item.Path))
        {
            StatusMessage = "Ese archivo ya no existe.";
            LoadRecent();
            return;
        }
        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{item.Path}\"") { UseShellExecute = true });
    }

    /// <summary>Añade archivos (de arrastrar o del diálogo) que se pasarán a la herramienta que se abra después.</summary>
    public void AddPendingFiles(IEnumerable<string> paths)
    {
        var added = 0;
        foreach (var path in paths)
        {
            if (!File.Exists(path) || !AcceptedExtensions.Contains(Path.GetExtension(path))) continue;
            if (_pendingFiles.Contains(path, StringComparer.OrdinalIgnoreCase)) continue;
            _pendingFiles.Add(path);
            added++;
        }
        RefreshPending();
        StatusMessage = added == 0
            ? "No se agregó ningún archivo compatible (PDF, JPG o PNG)."
            : $"{added} archivo(s) listos. Elija una herramienta para procesarlos.";
    }

    /// <summary>Guarda preferencias al cerrar la aplicación.</summary>
    public void SaveSettings() => _settings.Save();

    private void RefreshPending()
    {
        OnPropertyChanged(nameof(PendingText));
        OnPropertyChanged(nameof(HasPending));
    }

    /// <summary>Filtra por categoría (null = todas). Lo usa el menú lateral, única navegación por categoría.</summary>
    private void SetChip(ToolCategory? category)
    {
        _chipCategory = category;
        Rebuild();
    }

    private void OpenCard(ToolCardViewModel card)
    {
        if (!card.Tool.IsAvailable)
        {
            StatusMessage = $"{card.Name}: {card.StatusText}. {card.Note}".TrimEnd();
            return;
        }

        var ws = new WorkspaceViewModel(card.Tool);
        ws.CloseRequested = () => Workspace = null;
        ws.JobFinished = OnJobFinished;
        if (_pendingFiles.Count > 0)
        {
            ws.AddInputs(_pendingFiles);
            if (ws.Inputs.Count > 0)
            {
                _pendingFiles.Clear();
                RefreshPending();
            }
        }
        Workspace = ws;
        StatusMessage = $"Herramienta abierta: {card.Name}";
    }

    private void OnJobFinished(JobRecord job)
    {
        Jobs.Insert(0, job);
        if (job.Success)
        {
            foreach (var output in job.Outputs.Where(p => File.Exists(p)).Reverse())
            {
                _settings.RecentFiles.RemoveAll(p => string.Equals(p, output, StringComparison.OrdinalIgnoreCase));
                _settings.RecentFiles.Insert(0, output);
            }
            if (_settings.RecentFiles.Count > MaxRecent)
                _settings.RecentFiles.RemoveRange(MaxRecent, _settings.RecentFiles.Count - MaxRecent);
            _settings.Save();
            LoadRecent();
        }
        OnPropertyChanged(nameof(CompletedText));
        OnPropertyChanged(nameof(ErrorText));
        OnPropertyChanged(nameof(HasJobs));
        StatusMessage = job.Message;
    }

    private void LoadRecent()
    {
        RecentFiles.Clear();
        foreach (var path in _settings.RecentFiles.Where(p => File.Exists(p)).Take(MaxRecent))
            RecentFiles.Add(new RecentFileItem(Path.GetFileName(path), path));
        OnPropertyChanged(nameof(HasRecent));
    }

    private void Rebuild()
    {
        var query = SearchText.Trim();
        IEnumerable<ToolCardViewModel> items = _allCards;
        if (_favoritesOnly) items = items.Where(c => c.IsFavorite);
        if (_chipCategory is { } category) items = items.Where(c => c.Category == category);
        if (query.Length > 0)
            items = items.Where(c =>
                c.Id == query ||
                c.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                c.Description.Contains(query, StringComparison.OrdinalIgnoreCase));

        FilteredCards.Clear();
        foreach (var c in items) FilteredCards.Add(c);

        FavoriteCards.Clear();
        foreach (var c in _allCards.Where(c => c.IsFavorite)) FavoriteCards.Add(c);

        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(AvailabilityText));
        OnPropertyChanged(nameof(HasFavorites));
    }
}

