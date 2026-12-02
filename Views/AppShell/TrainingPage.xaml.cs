using System;
using TrainingApp.Controllers;
using TrainingApp.Services;

namespace TrainingApp.Views.AppShell;

public partial class TrainingPage : ContentPage
{
    private readonly RoutinesController routinesController = RoutinesController.Instance;
    private bool _isNavigating;

    public TrainingPage()
    {
        InitializeComponent();
    }

    private void UpdateCurrent()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (routinesController.CurrentRoutine != null)
            {
                LblName.Text = routinesController.CurrentRoutine.Name;
                BtnStart.IsEnabled = true;
            }
            else
            {
                LblName.Text = LocalizationService.Instance["Training_SelectPrompt"];
                BtnStart.IsEnabled = false;
            }
        });
    }

    private async void BtnStart_Clicked(object? sender, EventArgs e)
    {
        if (_isNavigating) return;
        _isNavigating = true;
        try
        {
            var loc = LocalizationService.Instance;
            if (routinesController.CurrentRoutine == null || routinesController.CurrentRoutine.Exercises.Count == 0)
            {
                await DisplayAlertAsync(loc["Common_Warning"], loc["Training_NoRoutineAlert"], loc["Common_Ok"]);
                return;
            }

            await Shell.Current.GoToAsync(nameof(WorkoutPage));
        }
        finally
        {
            _isNavigating = false;
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _isNavigating = false;
        routinesController.OnRoutinesUpdate -= UpdateCurrent;
        routinesController.OnRoutinesUpdate += UpdateCurrent;
        LocalizationService.Instance.OnLanguageChanged -= UpdateCurrent;
        LocalizationService.Instance.OnLanguageChanged += UpdateCurrent;
        UpdateCurrent();
    }

    protected override void OnDisappearing()
    {
        routinesController.OnRoutinesUpdate -= UpdateCurrent;
        LocalizationService.Instance.OnLanguageChanged -= UpdateCurrent;
        base.OnDisappearing();
    }
}
