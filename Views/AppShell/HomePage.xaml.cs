using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TrainingApp.Controllers;
using TrainingApp.Models;
using TrainingApp.Services;

namespace TrainingApp.Views.AppShell;

public partial class HomePage : ContentPage
{
    private readonly RoutinesController routinesController = RoutinesController.Instance;
    private CancellationTokenSource? _preloadCts;
    private bool _isActionBusy;

    public HomePage()
    {
        InitializeComponent();
        BindingContext = UserData.Instance.User;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _isActionBusy = false;
        routinesController.OnRoutinesUpdate -= RefreshRoutinesList;
        routinesController.OnRoutinesUpdate += RefreshRoutinesList;
        LocalizationService.Instance.OnLanguageChanged -= OnLanguageChanged;
        LocalizationService.Instance.OnLanguageChanged += OnLanguageChanged;

        try
        {
            bool wasEmpty = routinesController.Routines.Count == 0;
            await routinesController.LoadRoutines();
            if (!wasEmpty || routinesController.Routines.Count == 0)
            {
                RefreshRoutinesList();
            }
            StartBackgroundGifPreload();
            if (Shell.Current is TrainingApp.AppShell appShell)
            {
                await appShell.TryOpenPendingDeepLinkAsync();
            }
        }
        catch
        {
            RefreshRoutinesList();
        }
    }

    protected override void OnDisappearing()
    {
        routinesController.OnRoutinesUpdate -= RefreshRoutinesList;
        LocalizationService.Instance.OnLanguageChanged -= OnLanguageChanged;
        SafeCancellation.CancelAndClear(ref _preloadCts);
        base.OnDisappearing();
    }

    private void OnLanguageChanged()
    {
        routinesController.NotifyLocalizationChanged();
    }

    private void RefreshRoutinesList()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var list = routinesController.Routines.ToList();
            foreach (var r in list)
            {
                r.IsOfflineReady = GifCacheService.Instance.IsRoutineFullyCachedOffline(r);
            }
            EmptyStateBorder.IsVisible = list.Count == 0;
            BindableLayout.SetItemsSource(RutinasStackLayout, list);
        });
    }

    private void StartBackgroundGifPreload()
    {
        var cts = SafeCancellation.Replace(ref _preloadCts);
        var token = cts.Token;
        var snapshot = routinesController.Routines.ToList();

        _ = Task.Run(async () =>
        {
            try
            {
                await GifCacheService.Instance.PreloadAllRoutinesGifsAsync(snapshot, token);
            }
            catch
            {
                // Ignorar cancelación o pérdida de señal
            }
        });
    }

    private async void ButtonImg_Clicked(object? sender, EventArgs e)
    {
        if (_isActionBusy) return;
        if (sender is ImageButton btn && BtnNewRoutine.Id == btn.Id)
        {
            _isActionBusy = true;
            try
            {
                routinesController.EditingRoutine = null;
                await Shell.Current.GoToAsync(nameof(CreateRoutinePage));
            }
            catch
            {
            }
            finally
            {
                _isActionBusy = false;
            }
        }
    }

    private async void BtnCreateFirst_Clicked(object? sender, EventArgs e)
    {
        if (_isActionBusy) return;
        _isActionBusy = true;
        try
        {
            routinesController.EditingRoutine = null;
            await Shell.Current.GoToAsync(nameof(CreateRoutinePage));
        }
        catch
        {
        }
        finally
        {
            _isActionBusy = false;
        }
    }

    private async void BtnRestoreDefaults_Clicked(object? sender, EventArgs e)
    {
        if (_isActionBusy) return;
        _isActionBusy = true;
        try
        {
            await routinesController.RestoreDefaultsAsync();
            StartBackgroundGifPreload();
        }
        catch
        {
        }
        finally
        {
            _isActionBusy = false;
        }
    }

    private async void BtnScanQr_Clicked(object? sender, EventArgs e)
    {
        if (_isActionBusy) return;
        _isActionBusy = true;
        try
        {
            await Shell.Current.GoToAsync(nameof(ScanRoutinePage));
        }
        catch
        {
        }
        finally
        {
            _isActionBusy = false;
        }
    }

    private async void BtnShareRoutine_Clicked(object? sender, EventArgs e)
    {
        if (_isActionBusy) return;
        if (sender is Button btn && btn.CommandParameter is Routine selectedRoutine)
        {
            _isActionBusy = true;
            try
            {
                routinesController.SharingRoutine = selectedRoutine;
                await Shell.Current.GoToAsync(nameof(ShareRoutinePage));
            }
            catch
            {
            }
            finally
            {
                _isActionBusy = false;
            }
        }
    }

    private async void BtnEditRoutine_Clicked(object? sender, EventArgs e)
    {
        if (_isActionBusy) return;
        if (sender is Button btn && btn.CommandParameter is Routine selectedRoutine)
        {
            _isActionBusy = true;
            try
            {
                routinesController.EditingRoutine = selectedRoutine;
                await Shell.Current.GoToAsync(nameof(CreateRoutinePage));
            }
            catch
            {
            }
            finally
            {
                _isActionBusy = false;
            }
        }
    }

    private async void BtnDeleteRoutine_Clicked(object? sender, EventArgs e)
    {
        if (_isActionBusy) return;
        if (sender is not Button btn || btn.CommandParameter is not Routine selectedRoutine)
            return;

        _isActionBusy = true;
        try
        {
            var loc = LocalizationService.Instance;
            bool confirm = await DisplayAlertAsync(
                loc["Home_DeleteConfirmTitle"],
                loc.Format("Home_DeleteConfirmMessage", selectedRoutine.Name),
                loc["Common_Delete"],
                loc["Common_Cancel"]);

            if (confirm)
            {
                await routinesController.DeleteRoutineAsync(selectedRoutine);
            }
        }
        catch
        {
        }
        finally
        {
            _isActionBusy = false;
        }
    }

    private async void Button_Clicked(object? sender, EventArgs e)
    {
        if (_isActionBusy) return;
        if (sender is Button btn && btn.CommandParameter is Routine selectedRoutine)
        {
            _isActionBusy = true;
            try
            {
                routinesController.SetCurrentRoutine(selectedRoutine);
                await Shell.Current.GoToAsync("//Training");
            }
            catch
            {
            }
            finally
            {
                _isActionBusy = false;
            }
        }
    }
}
