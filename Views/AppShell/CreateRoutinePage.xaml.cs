using CsvHelper;
using CsvHelper.Configuration;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TrainingApp.Controllers;
using TrainingApp.Models;
using TrainingApp.Services;

namespace TrainingApp.Views.AppShell;

public partial class CreateRoutinePage : ContentPage
{
    private static readonly string[] FilterBodyParts =
    {
        "all", "chest", "back", "upper legs", "lower legs", "shoulders", "upper arms", "waist", "cardio"
    };

    private string _selectedBodyPart = "all";
    private string? _nextApiCursor;
    private string? _editingRoutineId;
    private Exercise? _previewingExercise;
    private bool _isSaving;
    private System.Threading.CancellationTokenSource? _searchDebounceCts;

    public ObservableCollection<Exercise> CatalogExercises { get; } = new();
    public ObservableCollection<Exercise> SelectedExercises { get; } = new();

    // Alias de compatibilidad
    public ObservableCollection<Exercise> Exercises => CatalogExercises;

    public CreateRoutinePage()
    {
        InitializeComponent();
        BindingContext = this;
        SelectedExercises.CollectionChanged += (_, _) => UpdateRoutineTabHeader();
        BuildFilterChips();
        ConfigureEditOrCreateMode();
        SwitchTab(showRoutine: _editingRoutineId != null);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        LocalizationService.Instance.OnLanguageChanged -= OnLanguageChanged;
        LocalizationService.Instance.OnLanguageChanged += OnLanguageChanged;
        await InitializeCatalogAsync();
        UpdateRoutineTabHeader();
    }

    protected override void OnDisappearing()
    {
        LocalizationService.Instance.OnLanguageChanged -= OnLanguageChanged;
        SafeCancellation.CancelAndClear(ref _searchDebounceCts);
        PreviewGifImage.IsAnimationPlaying = false;
        RoutinesController.Instance.EditingRoutine = null;
        base.OnDisappearing();
    }

    protected override bool OnBackButtonPressed()
    {
        if (PreviewOverlay.IsVisible)
        {
            BtnClosePreview_Clicked(this, EventArgs.Empty);
            return true;
        }
        return base.OnBackButtonPressed();
    }

    private void OnLanguageChanged()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            foreach (var ex in CatalogExercises) ex.NotifyLocalizationChanged();
            foreach (var ex in SelectedExercises) ex.NotifyLocalizationChanged();
            BuildFilterChips();
            UpdateRoutineTabHeader();
            Title = _editingRoutineId != null
                ? LocalizationService.Instance["Builder_TitleEdit"]
                : LocalizationService.Instance["Builder_TitleCreate"];
            btnAgregar.Text = _editingRoutineId != null
                ? LocalizationService.Instance["Builder_UpdateButton"]
                : LocalizationService.Instance["Builder_SaveButton"];
        });
    }

    private void ConfigureEditOrCreateMode()
    {
        var editing = RoutinesController.Instance.EditingRoutine;
        if (editing != null)
        {
            var copy = editing.Clone();
            _editingRoutineId = copy.Id;
            EntName.Text = copy.Name;
            EntDescanso.Text = copy.RestingTime.ToString(CultureInfo.InvariantCulture);
            foreach (var ex in copy.Exercises)
            {
                ex.NormalizeTargets();
                SelectedExercises.Add(ex);
            }
            Title = LocalizationService.Instance["Builder_TitleEdit"];
            btnAgregar.Text = LocalizationService.Instance["Builder_UpdateButton"];
        }
        else
        {
            _editingRoutineId = null;
            Title = LocalizationService.Instance["Builder_TitleCreate"];
            btnAgregar.Text = LocalizationService.Instance["Builder_SaveButton"];
        }
    }

    private async Task InitializeCatalogAsync()
    {
        if (CatalogExercises.Count > 0)
            return;

        CatalogSpinner.IsVisible = true;
        CatalogSpinner.IsRunning = true;
        try
        {
            await ExerciseCatalogService.Instance.EnsureInitializedAsync();
            RefreshLocalCatalog();
        }
        finally
        {
            CatalogSpinner.IsRunning = false;
            CatalogSpinner.IsVisible = false;
        }
    }

    private void RefreshLocalCatalog()
    {
        string query = SearchEntry.Text?.Trim() ?? string.Empty;
        var items = ExerciseCatalogService.Instance.FilterLocal(_selectedBodyPart, query);
        CatalogExercises.Clear();
        foreach (var item in items)
        {
            CatalogExercises.Add(item);
        }
        UpdateCatalogAddedCounts();
    }

    private void UpdateCatalogAddedCounts()
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var sel in SelectedExercises)
        {
            string key = !string.IsNullOrWhiteSpace(sel.ExerciseId) ? sel.ExerciseId : sel.DisplayName;
            counts[key] = counts.TryGetValue(key, out int prev) ? prev + 1 : 1;
        }

        foreach (var cat in CatalogExercises)
        {
            string key = !string.IsNullOrWhiteSpace(cat.ExerciseId) ? cat.ExerciseId : cat.DisplayName;
            cat.AddedInRoutineCount = counts.TryGetValue(key, out int count) ? count : 0;
        }
    }

    private void BuildFilterChips()
    {
        FilterChipsStack.Children.Clear();
        string lang = LocalizationService.Instance.CurrentLanguage;

        foreach (string bp in FilterBodyParts)
        {
            bool isSelected = string.Equals(bp, _selectedBodyPart, StringComparison.OrdinalIgnoreCase);
            string label = bp == "all"
                ? LocalizationService.Instance["Builder_FilterAll"]
                : ExerciseTranslator.TranslateBodyPart(bp, lang);

            var chip = new Button
            {
                Text = label,
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 16,
                HeightRequest = 34,
                MinimumHeightRequest = 0,
                MinimumWidthRequest = 0,
                Padding = new Thickness(14, 0),
                BackgroundColor = isSelected ? Color.FromArgb("#896CFE") : Color.FromArgb("#E8E4F8"),
                TextColor = isSelected ? Colors.White : Colors.Black,
                CommandParameter = bp
            };
            chip.Clicked += FilterChip_Clicked;
            FilterChipsStack.Children.Add(chip);
        }
    }

    private void FilterChip_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string bp)
        {
            _selectedBodyPart = bp;
            _nextApiCursor = null;
            BuildFilterChips();
            RefreshLocalCatalog();
        }
    }

    private async void SearchEntry_TextChanged(object? sender, TextChangedEventArgs e)
    {
        var cts = SafeCancellation.Replace(ref _searchDebounceCts);
        try
        {
            await Task.Delay(150, cts.Token);
            if (!cts.IsCancellationRequested)
            {
                RefreshLocalCatalog();
            }
        }
        catch
        {
            // Debounce cancelado por nueva pulsación
        }
    }

    private async void BtnSearchOnline_Clicked(object? sender, EventArgs e)
    {
        string query = SearchEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(query))
        {
            await LoadMoreFromApiAsync(resetCursor: true);
            return;
        }

        CatalogSpinner.IsVisible = true;
        CatalogSpinner.IsRunning = true;
        CatalogStatusLabel.IsVisible = false;
        try
        {
            var results = await ExerciseCatalogService.Instance.SearchOnlineAsync(query);
            CatalogExercises.Clear();
            foreach (var ex in results)
            {
                GifCacheService.Instance.GetCachedGifPathIfExists(ex);
                CatalogExercises.Add(ex);
            }
        }
        catch
        {
            CatalogStatusLabel.Text = LocalizationService.Instance["Builder_OfflineNotice"];
            CatalogStatusLabel.IsVisible = true;
            RefreshLocalCatalog();
        }
        finally
        {
            CatalogSpinner.IsRunning = false;
            CatalogSpinner.IsVisible = false;
        }
    }

    private async void BtnLoadMore_Clicked(object? sender, EventArgs e)
    {
        await LoadMoreFromApiAsync(resetCursor: false);
    }

    private async Task LoadMoreFromApiAsync(bool resetCursor)
    {
        if (resetCursor) _nextApiCursor = null;

        CatalogSpinner.IsVisible = true;
        CatalogSpinner.IsRunning = true;
        CatalogStatusLabel.IsVisible = false;
        try
        {
            var page = await ExerciseCatalogService.Instance.FetchPageFromApiAsync(_selectedBodyPart, _nextApiCursor, limit: 25);
            if (!page.FromNetwork)
            {
                CatalogStatusLabel.Text = LocalizationService.Instance["Builder_OfflineNotice"];
                CatalogStatusLabel.IsVisible = true;
                return;
            }

            _nextApiCursor = page.HasNextPage ? page.NextCursor : null;
            RefreshLocalCatalog();
        }
        finally
        {
            CatalogSpinner.IsRunning = false;
            CatalogSpinner.IsVisible = false;
        }
    }

    private void SwitchTab(bool showRoutine)
    {
        CatalogView.IsVisible = !showRoutine;
        RoutineConfigView.IsVisible = showRoutine;

        BtnTabCatalog.BackgroundColor = !showRoutine ? Color.FromArgb("#896CFE") : Color.FromArgb("#E8E4F8");
        BtnTabCatalog.TextColor = !showRoutine ? Colors.White : Colors.Black;

        BtnTabRoutine.BackgroundColor = showRoutine ? Color.FromArgb("#896CFE") : Color.FromArgb("#E8E4F8");
        BtnTabRoutine.TextColor = showRoutine ? Colors.White : Colors.Black;
    }

    private void UpdateRoutineTabHeader()
    {
        BtnTabRoutine.Text = LocalizationService.Instance.Format("Builder_TabRoutine", SelectedExercises.Count);
        EmptySelectedNotice.IsVisible = SelectedExercises.Count == 0;
        UpdateCatalogAddedCounts();
    }

    private void BtnTabCatalog_Clicked(object? sender, EventArgs e) => SwitchTab(showRoutine: false);
    private void BtnTabRoutine_Clicked(object? sender, EventArgs e) => SwitchTab(showRoutine: true);

    private async void BtnAddExercise_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is Exercise item)
        {
            await AddExerciseToRoutineAsync(item);
        }
    }

    private async Task AddExerciseToRoutineAsync(Exercise item)
    {
        var hydrated = await ExerciseCatalogService.Instance.EnsureFullDetailsAsync(item);
        var clone = hydrated.Clone();
        clone.NormalizeTargets();
        SelectedExercises.Add(clone);
        _ = GifCacheService.Instance.EnsureGifCachedAsync(clone);
    }

    private async void BtnPreviewExercise_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not Exercise item)
            return;

        _previewingExercise = item;
        PreviewGifImage.IsAnimationPlaying = false;
        PreviewGifImage.Source = null;
        PreviewTitleLabel.Text = item.DisplayName;
        PreviewMetaLabel.Text = $"{item.DisplayGroup} • {item.DisplayMuscle} • {item.DisplayEquipment}";
        PreviewInstructionsLabel.Text = item.DisplayDescription;
        PreviewOverlay.IsVisible = true;

        var hydrated = await ExerciseCatalogService.Instance.EnsureFullDetailsAsync(item);
        if (!PreviewOverlay.IsVisible || !ReferenceEquals(_previewingExercise, item))
            return;

        _previewingExercise = hydrated;
        PreviewTitleLabel.Text = hydrated.DisplayName;
        PreviewMetaLabel.Text = $"{hydrated.DisplayGroup} • {hydrated.DisplayMuscle} • {hydrated.DisplayEquipment}";
        PreviewInstructionsLabel.Text = hydrated.DisplayDescription;

        string? cachedPath = GifCacheService.Instance.GetCachedGifPathIfExists(hydrated)
            ?? await GifCacheService.Instance.EnsureGifCachedAsync(hydrated);

        if (!PreviewOverlay.IsVisible || !ReferenceEquals(_previewingExercise, hydrated))
            return;

        PreviewGifImage.IsAnimationPlaying = false;
        PreviewGifImage.Source = !string.IsNullOrWhiteSpace(cachedPath)
            ? ImageSource.FromFile(cachedPath)
            : hydrated.ResolvedMediaSource;
        await Task.Yield();
        if (PreviewOverlay.IsVisible && ReferenceEquals(_previewingExercise, hydrated))
        {
            PreviewGifImage.IsAnimationPlaying = true;
        }
    }

    private void BtnClosePreview_Clicked(object? sender, EventArgs e)
    {
        PreviewGifImage.IsAnimationPlaying = false;
        PreviewOverlay.IsVisible = false;
        _previewingExercise = null;
    }

    private async void BtnAddFromPreview_Clicked(object? sender, EventArgs e)
    {
        if (_previewingExercise != null)
        {
            await AddExerciseToRoutineAsync(_previewingExercise);
        }
        BtnClosePreview_Clicked(sender, e);
    }

    // Helpers públicos puros y testeables para manipulación de ejercicios seleccionados
    public static void AdjustExerciseSeries(Exercise exercise, int delta)
    {
        if (exercise == null) return;
        exercise.Series = Math.Clamp(exercise.Series + delta, 1, 20);
    }

    public static void ToggleExerciseMode(Exercise exercise)
    {
        if (exercise == null) return;
        exercise.IsReps = !exercise.IsReps;
    }

    public static void AdjustExerciseTarget(Exercise exercise, int stepCount)
    {
        if (exercise == null) return;
        if (exercise.IsReps)
        {
            exercise.Reps = Math.Clamp(exercise.Reps + stepCount, 1, 200);
        }
        else
        {
            exercise.CountDown = Math.Clamp(exercise.CountDown + (stepCount * 5), 5, 600);
        }
    }

    public static void MoveExercise(ObservableCollection<Exercise> collection, Exercise exercise, int direction)
    {
        if (collection == null || exercise == null) return;
        int currentIndex = collection.IndexOf(exercise);
        if (currentIndex < 0) return;

        int targetIndex = currentIndex + direction;
        if (targetIndex < 0 || targetIndex >= collection.Count) return;

        collection.Move(currentIndex, targetIndex);
    }

    private void BtnSeriesMinus_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is Exercise ex) AdjustExerciseSeries(ex, -1);
    }

    private void BtnSeriesPlus_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is Exercise ex) AdjustExerciseSeries(ex, +1);
    }

    private void BtnToggleMode_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is Exercise ex) ToggleExerciseMode(ex);
    }

    private void BtnTargetMinus_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is Exercise ex) AdjustExerciseTarget(ex, -1);
    }

    private void BtnTargetPlus_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is Exercise ex) AdjustExerciseTarget(ex, +1);
    }

    private void BtnMoveUp_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is Exercise ex) MoveExercise(SelectedExercises, ex, -1);
    }

    private void BtnMoveDown_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is Exercise ex) MoveExercise(SelectedExercises, ex, +1);
    }

    private void BtnRemoveExercise_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is Exercise ex) SelectedExercises.Remove(ex);
    }

    private async void btnAgregar_Clicked(object? sender, EventArgs e)
    {
        if (_isSaving)
            return;

        var loc = LocalizationService.Instance;

        string routineName = EntName.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(routineName))
        {
            SwitchTab(showRoutine: true);
            await DisplayAlertAsync(loc["Common_Validation"], loc["Builder_ValidationName"], loc["Common_Ok"]);
            return;
        }

        if (!int.TryParse(EntDescanso.Text?.Trim(), out int restingSeconds) || restingSeconds < 5 || restingSeconds > 600)
        {
            SwitchTab(showRoutine: true);
            await DisplayAlertAsync(loc["Common_Validation"], loc["Builder_ValidationRest"], loc["Common_Ok"]);
            return;
        }

        if (SelectedExercises.Count == 0)
        {
            await DisplayAlertAsync(loc["Common_Validation"], loc["Builder_ValidationExercises"], loc["Common_Ok"]);
            return;
        }

        foreach (var ex in SelectedExercises)
        {
            if (!ex.TryCommitInputTexts(out string errorKey))
            {
                SwitchTab(showRoutine: true);
                await DisplayAlertAsync(loc["Common_Validation"], $"{ex.DisplayName}: {loc[errorKey]}", loc["Common_Ok"]);
                return;
            }
        }

        _isSaving = true;
        btnAgregar.IsEnabled = false;
        try
        {
            var normalizedList = SelectedExercises.Select(ex =>
            {
                var copy = ex.Clone();
                copy.NormalizeTargets();
                return copy;
            }).ToList();

            var routine = new Routine
            {
                Id = _editingRoutineId ?? Guid.NewGuid().ToString("N"),
                Name = routineName,
                RestingTime = restingSeconds,
                Exercises = normalizedList
            };

            await RoutinesController.Instance.SaveOrUpdateRoutineAsync(routine);
            _ = GifCacheService.Instance.PreloadRoutineGifsAsync(routine);

            await DisplayAlertAsync(loc["Common_Success"], loc.Format("Builder_SavedSuccess", routineName), loc["Common_Ok"]);
            await Shell.Current.GoToAsync("..");
        }
        finally
        {
            _isSaving = false;
            btnAgregar.IsEnabled = true;
        }
    }

    /// <summary>
    /// Conservado para retrocompatibilidad con pruebas unitarias heredadas de Exercise.csv.
    /// </summary>
    public static List<Exercise> LoadCsvFromEmbeddedResource()
    {
        var exercises = new List<Exercise>();
        var assembly = Assembly.GetExecutingAssembly();
        const string resourceName = "TrainingApp.Resources.Raw.Exercise.csv";

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
            throw new FileNotFoundException("No se encontró el archivo CSV como recurso incrustado.");

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            TrimOptions = TrimOptions.Trim,
            MissingFieldFound = null,
            BadDataFound = null
        };

        using var csv = new CsvReader(reader, config);
        if (!csv.Read())
            return exercises;

        csv.ReadHeader();

        while (csv.Read())
        {
            string name = csv.GetField(0)?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
                continue;

            string description = csv.GetField(1)?.Trim() ?? "Sin descripción";
            string group = csv.GetField(2)?.Trim() ?? "Desconocido";
            string muscle = csv.GetField(3)?.Trim() ?? "Desconocido";
            string difficulty = csv.GetField(4)?.Trim() ?? "Principiante";
            string image = csv.GetField(5)?.Trim() ?? string.Empty;
            string equipment = csv.GetField(6)?.Trim() ?? "Ninguno";

            string rawIsReps = csv.GetField(7)?.Trim() ?? string.Empty;
            bool isReps = !bool.TryParse(rawIsReps, out bool parsedIsReps) || parsedIsReps;

            string rawReps = csv.GetField(8)?.Trim() ?? string.Empty;
            int reps = int.TryParse(rawReps, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedReps) ? parsedReps : 0;

            string rawCountDown = csv.GetField(9)?.Trim() ?? string.Empty;
            int countDown = int.TryParse(rawCountDown, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedCountDown) ? parsedCountDown : 0;

            if (isReps && reps <= 0)
                reps = 12;
            else if (!isReps && countDown <= 0)
                countDown = 60;

            exercises.Add(new Exercise
            {
                Name = name,
                NameEs = name,
                Description = description,
                DescriptionEs = description,
                Group = group,
                Muscle = muscle,
                Difficulty = difficulty,
                Image = image,
                Equipment = equipment,
                Series = 4,
                IsReps = isReps,
                Reps = reps,
                CountDown = countDown
            });
        }

        return exercises;
    }
}
