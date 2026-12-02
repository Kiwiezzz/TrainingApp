using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TrainingApp.Controllers;
using TrainingApp.Models;
using TrainingApp.Services;

namespace TrainingApp.Views.AppShell;

public readonly record struct SeriesStepTransition(
    bool IsWorkoutComplete,
    bool MoveToNextExercise,
    int NextExerciseIndex,
    int NextSeries);

public partial class WorkoutPage : ContentPage
{
    private readonly RoutinesController routinesController = RoutinesController.Instance;

    private int seconds;
    private bool _isStopwatchActive;
    private bool _isRoutineActive;
    private bool _isRestActive;
    private bool _isPageActive = true;
    private bool _isCompleted;
    private System.Timers.Timer? _timer;
    private readonly List<Exercise> exercises;
    private int _currentExerciseIndex;
    private readonly int RestDuration;
    private int seriesCount = 1;
    private Exercise? _lastDisplayedExercise;

    public WorkoutPage()
    {
        InitializeComponent();

        exercises = routinesController.CurrentRoutine?.Exercises ?? new List<Exercise>();
        RestDuration = Math.Max(5, routinesController.CurrentRoutine?.RestingTime ?? 30);

        _timer = new System.Timers.Timer(1000);
        _timer.Elapsed += OnTimerElapsed;

        if (exercises.Count == 0)
        {
            ExerciseLabel.Text = LocalizationService.Instance["Workout_NoRoutine"];
            StartButton.IsVisible = false;
        }
    }

    protected override void OnDisappearing()
    {
        _isPageActive = false;
        if (_timer != null)
        {
            _timer.Elapsed -= OnTimerElapsed;
            _timer.Stop();
            _timer.Dispose();
            _timer = null;
        }
        RestSoundService.Instance.StopCurrent();
        ImgExercise.IsAnimationPlaying = false;
        base.OnDisappearing();
    }

    public static string FormatExerciseTarget(Exercise exercise)
    {
        return exercise.SingleSetTarget;
    }

    public static SeriesStepTransition EvaluateSeriesStep(
        int currentSeries,
        int exerciseTargetSeries,
        int currentExerciseIndex,
        int totalExercises)
    {
        int target = Math.Clamp(exerciseTargetSeries <= 0 ? 4 : exerciseTargetSeries, 1, 20);
        if (currentSeries < target)
        {
            return new SeriesStepTransition(
                IsWorkoutComplete: false,
                MoveToNextExercise: false,
                NextExerciseIndex: currentExerciseIndex,
                NextSeries: currentSeries + 1);
        }

        if (currentExerciseIndex + 1 < totalExercises)
        {
            return new SeriesStepTransition(
                IsWorkoutComplete: false,
                MoveToNextExercise: true,
                NextExerciseIndex: currentExerciseIndex + 1,
                NextSeries: 1);
        }

        return new SeriesStepTransition(
            IsWorkoutComplete: true,
            MoveToNextExercise: false,
            NextExerciseIndex: currentExerciseIndex,
            NextSeries: currentSeries);
    }

    private int GetTargetSeriesForIndex(int index)
    {
        if (index < 0 || index >= exercises.Count)
            return 4;

        int raw = exercises[index].Series;
        return Math.Clamp(raw <= 0 ? 4 : raw, 1, 20);
    }

    private int GetCurrentTargetSeries() => GetTargetSeriesForIndex(_currentExerciseIndex);

    private async Task DisplayAnimatedGifAsync(Exercise current, bool forceReload = false)
    {
        if (!_isPageActive || _isCompleted || _isRestActive)
            return;

        if (!forceReload && ReferenceEquals(_lastDisplayedExercise, current) && ImgExercise.Source != null)
        {
            ImgExercise.IsAnimationPlaying = true;
            return;
        }

        _lastDisplayedExercise = current;
        string? cachedPath = GifCacheService.Instance.GetCachedGifPathIfExists(current);
        ImageSource source;
        if (!string.IsNullOrWhiteSpace(cachedPath))
        {
            source = ImageSource.FromFile(cachedPath);
        }
        else
        {
            source = current.ResolvedMediaSource;
            _ = CacheAndSwapIfStillCurrentAsync(current);
        }

        ImgExercise.IsAnimationPlaying = false;
        ImgExercise.Source = source;
        await Task.Yield();
        if (_isPageActive && !_isCompleted && !_isRestActive && ReferenceEquals(_lastDisplayedExercise, current))
        {
            ImgExercise.IsAnimationPlaying = true;
        }
    }

    private async Task CacheAndSwapIfStillCurrentAsync(Exercise targetExercise)
    {
        try
        {
            string? downloaded = await GifCacheService.Instance.EnsureGifCachedAsync(targetExercise);
            if (string.IsNullOrWhiteSpace(downloaded) || !_isPageActive || _isCompleted)
                return;

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                if (!_isPageActive || _isCompleted || _isRestActive)
                    return;

                if (_currentExerciseIndex < exercises.Count && ReferenceEquals(exercises[_currentExerciseIndex], targetExercise))
                {
                    ImgExercise.IsAnimationPlaying = false;
                    ImgExercise.Source = ImageSource.FromFile(downloaded);
                    await Task.Yield();
                    if (_isPageActive && !_isCompleted && !_isRestActive && ReferenceEquals(exercises[_currentExerciseIndex], targetExercise))
                    {
                        ImgExercise.IsAnimationPlaying = true;
                    }
                }
            });
        }
        catch
        {
            // Ignorar si la página se cerró mientras finalizaba la descarga en segundo plano
        }
    }

    private void OnTimerElapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        if (!_isPageActive)
            return;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (!_isPageActive || _timer == null)
                return;

            if (_isStopwatchActive)
            {
                seconds++;
                TimeLabel.Text = TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss");
            }
            else if (_isRestActive)
            {
                if (seconds > 1)
                {
                    seconds--;
                    TimeLabel.Text = TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss");
                }
                else
                {
                    seconds = 0;
                    TimeLabel.Text = "00:00:00";
                    _timer.Stop();
                    _ = RestSoundService.Instance.PlayRestFinishedAlertAsync();
                    AdvanceAfterRest();
                }
            }
            else if (_isRoutineActive)
            {
                if (seconds > 1)
                {
                    seconds--;
                    TimeLabel.Text = TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss");
                }
                else
                {
                    seconds = 0;
                    TimeLabel.Text = "00:00:00";
                    _ = RestSoundService.Instance.PlayRestFinishedAlertAsync();
                    FinishActiveSeries();
                }
            }
        });
    }

    private void AdvanceAfterRest()
    {
        if (!_isPageActive)
            return;

        _isRestActive = false;
        RestBannerBorder.IsVisible = false;
        AddRestTimeButton.IsVisible = false;

        var step = EvaluateSeriesStep(seriesCount, GetCurrentTargetSeries(), _currentExerciseIndex, exercises.Count);
        if (step.IsWorkoutComplete)
        {
            CompleteWorkout();
            return;
        }

        _currentExerciseIndex = step.NextExerciseIndex;
        seriesCount = step.NextSeries;

        if (step.MoveToNextExercise)
        {
            CargarSiguienteEjercicio();
        }
        else
        {
            StartNextExercise();
        }
    }

    private void FinishActiveSeries()
    {
        if (!_isPageActive)
            return;

        _timer?.Stop();
        _isStopwatchActive = false;
        _isRoutineActive = false;

        var step = EvaluateSeriesStep(seriesCount, GetCurrentTargetSeries(), _currentExerciseIndex, exercises.Count);
        if (step.IsWorkoutComplete)
        {
            CompleteWorkout();
            return;
        }

        var loc = LocalizationService.Instance;
        seconds = RestDuration;
        TimeLabel.Text = TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss");
        ExerciseLabel.Text = loc["Workout_RestTitle"];

        // Ocultar el ejercicio anterior y mostrar claramente qué sigue
        StackData.IsVisible = false;
        ImgExercise.IsAnimationPlaying = false;
        RestBannerBorder.IsVisible = true;
        RestSubtitleLabel.Text = loc["Workout_RestSubtitle"];

        var nextEx = exercises[step.NextExerciseIndex];
        int nextTotalSets = GetTargetSeriesForIndex(step.NextExerciseIndex);
        RestNextLabel.Text = loc.Format("Workout_RestNextExercise", nextEx.DisplayName, step.NextSeries, nextTotalSets);

        AddRestTimeButton.IsVisible = true;
        ActiveControlsStack.IsVisible = true;
        _isRestActive = true;
        _timer?.Start();
    }

    private void CompleteWorkout()
    {
        _isCompleted = true;
        _timer?.Stop();
        _isStopwatchActive = false;
        _isRoutineActive = false;
        _isRestActive = false;

        ImgExercise.IsAnimationPlaying = false;
        RestBannerBorder.IsVisible = false;
        ProgressLabel.IsVisible = false;
        StackData.IsVisible = false;
        StackStart.IsVisible = false;
        ActiveControlsStack.IsVisible = false;
        AddRestTimeButton.IsVisible = false;
        BackHomeButton.IsVisible = true;
        TimeLabel.Text = "00:00:00";
        ExerciseLabel.Text = LocalizationService.Instance["Workout_Completed"];
    }

    public void CargarSiguienteEjercicio()
    {
        if (!_isPageActive)
            return;

        if (_currentExerciseIndex >= exercises.Count)
        {
            CompleteWorkout();
            return;
        }

        seriesCount = 1;
        var loc = LocalizationService.Instance;
        var current = exercises[_currentExerciseIndex];
        int totalSeries = GetCurrentTargetSeries();

        RestBannerBorder.IsVisible = false;
        ProgressLabel.IsVisible = true;
        ProgressLabel.Text = loc.Format("Workout_ExerciseProgress", _currentExerciseIndex + 1, exercises.Count);
        ExerciseLabel.Text = current.DisplayName;
        StackData.IsVisible = true;
        SeriesLabel.Text = loc.Format("Workout_SetProgress", seriesCount, totalSeries);
        DescriptionLabel.Text = current.DisplayDescription;
        RepsLabel.Text = FormatExerciseTarget(current);
        TimeLabel.Text = TimeSpan.FromSeconds(current.IsReps ? 0 : Math.Max(5, current.CountDown)).ToString(@"hh\:mm\:ss");

        StackStart.IsVisible = true;
        ActiveControlsStack.IsVisible = false;
        AddRestTimeButton.IsVisible = false;

        _isRoutineActive = false;
        _isStopwatchActive = false;
        _isRestActive = false;
        _timer?.Stop();

        _ = LoadGifSafeAsync(current, forceReload: true);
    }

    private async Task LoadGifSafeAsync(Exercise current, bool forceReload)
    {
        try
        {
            await DisplayAnimatedGifAsync(current, forceReload);
        }
        catch
        {
            // Evitar excepción no controlada si la página se desmontó durante la carga
        }
    }

    private void StartRoutineButton_Clicked(object? sender, EventArgs e)
    {
        StackStart.IsVisible = false;
        ActiveControlsStack.IsVisible = true;
        AddRestTimeButton.IsVisible = false;
        StartNextExercise();
    }

    private void StartNextExercise()
    {
        if (!_isPageActive)
            return;

        if (_currentExerciseIndex >= exercises.Count)
        {
            CompleteWorkout();
            return;
        }

        var loc = LocalizationService.Instance;
        var current = exercises[_currentExerciseIndex];
        int totalSeries = GetCurrentTargetSeries();

        RestBannerBorder.IsVisible = false;
        ProgressLabel.IsVisible = true;
        ProgressLabel.Text = loc.Format("Workout_ExerciseProgress", _currentExerciseIndex + 1, exercises.Count);
        ExerciseLabel.Text = current.DisplayName;
        StackData.IsVisible = true;
        SeriesLabel.Text = loc.Format("Workout_SetProgress", seriesCount, totalSeries);
        DescriptionLabel.Text = current.DisplayDescription;
        RepsLabel.Text = FormatExerciseTarget(current);

        if (current.IsReps)
        {
            seconds = 0;
            _isStopwatchActive = true;
            _isRoutineActive = true;
        }
        else
        {
            seconds = Math.Max(1, current.CountDown);
            _isStopwatchActive = false;
            _isRoutineActive = true;
        }

        TimeLabel.Text = TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss");
        ActiveControlsStack.IsVisible = true;
        AddRestTimeButton.IsVisible = false;
        _timer?.Start();

        _ = LoadGifSafeAsync(current, forceReload: false);
    }

    private void AddRestTimeButton_Clicked(object? sender, EventArgs e)
    {
        if (_isRestActive)
        {
            seconds = Math.Min(600, seconds + 15);
            TimeLabel.Text = TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss");
        }
    }

    private void StopButton_Clicked(object? sender, EventArgs e)
    {
        if (_isRestActive)
        {
            _timer?.Stop();
            AdvanceAfterRest();
        }
        else if (_isRoutineActive)
        {
            FinishActiveSeries();
        }
    }

    private void StartRoutineButton_Clicked_1(object? sender, EventArgs e)
    {
        if (exercises.Count == 0)
            return;

        StartButton.IsVisible = false;
        CargarSiguienteEjercicio();
    }

    private async void BackHomeButton_Clicked(object? sender, EventArgs e)
    {
        BackHomeButton.IsEnabled = false;
        await Shell.Current.GoToAsync("//Home");
    }
}
