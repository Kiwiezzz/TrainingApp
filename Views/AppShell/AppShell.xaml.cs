using System;
using System.Threading.Tasks;
using TrainingApp.Services;
using TrainingApp.Views.AppShell;

namespace TrainingApp;

public partial class AppShell : Shell
{
    private static bool _routesRegistered;
    private bool _isOpeningDeepLink;

    public AppShell()
    {
        InitializeComponent();
        RegisterRoutes();
        LocalizationService.Instance.OnLanguageChanged += RefreshTabTitles;
        RoutineShareService.Instance.OnPendingPayloadArrived += OnPendingDeepLinkArrived;
        RefreshTabTitles();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await TryOpenPendingDeepLinkAsync();
    }

    private void OnPendingDeepLinkArrived()
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                await TryOpenPendingDeepLinkAsync();
            }
            catch
            {
                // Evitar excepción no controlada en transición de Shell
            }
        });
    }

    public async Task TryOpenPendingDeepLinkAsync()
    {
        if (!RoutineShareService.Instance.HasPendingPayload || _isOpeningDeepLink)
            return;

        if (CurrentPage is ScanRoutinePage activeScanPage)
        {
            await activeScanPage.TryConsumeIncomingPayloadAsync();
            return;
        }

        _isOpeningDeepLink = true;
        try
        {
            await GoToAsync(nameof(ScanRoutinePage));
        }
        catch
        {
            // Ignorar error de navegación transitoria
        }
        finally
        {
            _isOpeningDeepLink = false;
        }
    }

    private void RefreshTabTitles()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var loc = LocalizationService.Instance;
            HomeTab.Title = loc["Tab_Home"];
            TrainTab.Title = loc["Tab_Train"];
            ProfileTab.Title = loc["Tab_Profile"];
            SettingsTab.Title = loc["Tab_Settings"];
        });
    }

    private static void RegisterRoutes()
    {
        if (_routesRegistered)
            return;

        Routing.RegisterRoute(nameof(CreateRoutinePage), typeof(CreateRoutinePage));
        Routing.RegisterRoute(nameof(ShareRoutinePage), typeof(ShareRoutinePage));
        Routing.RegisterRoute(nameof(ScanRoutinePage), typeof(ScanRoutinePage));
        Routing.RegisterRoute(nameof(WorkoutPage), typeof(WorkoutPage));
        Routing.RegisterRoute(nameof(NotificationCenterPage), typeof(NotificationCenterPage));
        Routing.RegisterRoute(nameof(CronoTemp), typeof(CronoTemp));
        Routing.RegisterRoute(nameof(Views.AppShell.Timer), typeof(Views.AppShell.Timer));
        _routesRegistered = true;
    }
}
