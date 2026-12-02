using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TrainingApp.Controllers;
using TrainingApp.Models;
using TrainingApp.Services;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace TrainingApp.Views.AppShell;

public partial class ScanRoutinePage : ContentPage
{
    public sealed class SingleShotScanGate
    {
        private int _locked;

        public bool TryAcquire() => Interlocked.CompareExchange(ref _locked, 1, 0) == 0;

        public void Reset() => Interlocked.Exchange(ref _locked, 0);
    }

    private readonly SingleShotScanGate _scanGate = new();
    private readonly SemaphoreSlim _cameraMountGate = new(1, 1);
    private CancellationTokenSource? _pageCts;
    private CameraBarcodeReaderView? _cameraView;
    private Routine? _pendingRoutine;
    private bool _isPageVisible;
    private bool _isRequestingPermission;
    private bool _isSaving;

    public ScanRoutinePage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _isPageVisible = true;
        SafeCancellation.Replace(ref _pageCts);

        try
        {
            if (await TryConsumeIncomingPayloadAsync())
                return;

            await MountAndStartCameraIfPermittedAsync();
        }
        catch
        {
            SetCameraUnavailable();
        }
    }

    protected override void OnDisappearing()
    {
        _isPageVisible = false;
        if (!_isRequestingPermission)
        {
            UnmountCameraView();
            SafeCancellation.CancelAndClear(ref _pageCts);
        }
        base.OnDisappearing();
    }

    public async Task<bool> TryConsumeIncomingPayloadAsync()
    {
        string? incoming = RoutineShareService.Instance.ConsumePendingPayload();
        if (string.IsNullOrWhiteSpace(incoming))
            return false;

        if (!_scanGate.TryAcquire())
            return false;

        UnmountCameraView();
        await ProcessRawPayloadAsync(incoming);
        return true;
    }

    private void UnmountCameraView()
    {
        try
        {
            if (_cameraView != null)
            {
                _cameraView.IsDetecting = false;
                _cameraView.BarcodesDetected -= BarcodeReaderView_BarcodesDetected;
                _cameraView.Handler?.DisconnectHandler();
                _cameraView = null;
            }
            CameraHostGrid.Children.Clear();
        }
        catch
        {
            _cameraView = null;
        }
    }

    private async Task MountAndStartCameraIfPermittedAsync()
    {
        if (!_isPageVisible || _pendingRoutine != null)
            return;

        if (DeviceInfo.Platform == DevicePlatform.WinUI)
        {
            SetCameraUnavailable();
            return;
        }

        await _cameraMountGate.WaitAsync();
        try
        {
            if (!_isPageVisible || _pendingRoutine != null)
                return;

            // Si la cámara ya está montada y activa, evitar destruir/recrear CameraX
            if (_cameraView != null)
            {
                _scanGate.Reset();
                _cameraView.IsDetecting = true;
                return;
            }

            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
            {
                _isRequestingPermission = true;
                try
                {
                    status = await Permissions.RequestAsync<Permissions.Camera>();
                }
                finally
                {
                    _isRequestingPermission = false;
                }

                // Esperar a que Android termine de reanudar MainActivity tras cerrar el diálogo de permisos
                await Task.Delay(200);
            }

            if (!_isPageVisible || _pendingRoutine != null)
                return;

            if (status != PermissionStatus.Granted)
            {
                SetCameraUnavailable();
                return;
            }

            if (_cameraView != null)
            {
                _scanGate.Reset();
                _cameraView.IsDetecting = true;
                return;
            }

            CameraUnavailableBanner.IsVisible = false;
            CameraFrameBorder.IsVisible = true;

            // Instanciar una única vista de cámara con la actividad ya reanudada y permiso otorgado
            var reader = new CameraBarcodeReaderView
            {
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
                CameraLocation = CameraLocation.Rear,
                IsDetecting = false,
                Options = new BarcodeReaderOptions
                {
                    Formats = BarcodeFormat.QrCode,
                    AutoRotate = true,
                    Multiple = false
                }
            };
            reader.BarcodesDetected += BarcodeReaderView_BarcodesDetected;
            _cameraView = reader;
            CameraHostGrid.Children.Add(reader);

            await Task.Delay(150);
            if (_isPageVisible && _pendingRoutine == null && ReferenceEquals(_cameraView, reader))
            {
                _scanGate.Reset();
                reader.IsDetecting = true;
            }
        }
        catch
        {
            SetCameraUnavailable();
        }
        finally
        {
            _cameraMountGate.Release();
        }
    }

    private void SetCameraUnavailable()
    {
        UnmountCameraView();
        CameraFrameBorder.IsVisible = false;
        CameraUnavailableBanner.IsVisible = true;
    }

    private void BarcodeReaderView_BarcodesDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        var match = e.Results?.FirstOrDefault(r => !string.IsNullOrWhiteSpace(r.Value));
        if (match == null)
            return;

        if (!RoutineShareService.TryExtractToken(match.Value, out _))
            return;

        if (!_scanGate.TryAcquire())
            return;

        string detectedText = match.Value;
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                UnmountCameraView();
                await ProcessRawPayloadAsync(detectedText);
            }
            catch
            {
                await ResumeScannerAsync();
            }
        });
    }

    private async void BtnPickQrImage_Clicked(object? sender, EventArgs e)
    {
        if (!_scanGate.TryAcquire())
            return;

        var loc = LocalizationService.Instance;
        try
        {
            UnmountCameraView();
            var result = await FilePicker.PickAsync(new PickOptions
            {
                FileTypes = FilePickerFileType.Images,
                PickerTitle = loc["Scan_PickQrImageTitle"]
            });

            if (result == null)
            {
                await ResumeScannerAsync();
                return;
            }

            BusySpinner.IsVisible = true;
            BusySpinner.IsRunning = true;

            byte[] imageBytes;
            await using (var stream = await result.OpenReadAsync())
            using (var ms = new MemoryStream())
            {
                await stream.CopyToAsync(ms);
                imageBytes = ms.ToArray();
            }

            string? decodedText = await Task.Run(() => RoutineShareService.DecodeQrTextFromImageBytes(imageBytes));
            if (string.IsNullOrWhiteSpace(decodedText))
            {
                BusySpinner.IsRunning = false;
                BusySpinner.IsVisible = false;
                await DisplayAlertAsync(loc["Common_Warning"], loc["Scan_InvalidPayload"], loc["Common_Ok"]);
                await ResumeScannerAsync();
                return;
            }

            await ProcessRawPayloadAsync(decodedText);
        }
        catch (Exception ex)
        {
            BusySpinner.IsRunning = false;
            BusySpinner.IsVisible = false;
            await DisplayAlertAsync(loc["Common_Error"], ex.Message, loc["Common_Ok"]);
            await ResumeScannerAsync();
        }
    }

    private async void BtnPasteClipboard_Clicked(object? sender, EventArgs e)
    {
        if (!_scanGate.TryAcquire())
            return;

        var loc = LocalizationService.Instance;
        try
        {
            UnmountCameraView();
            string? clipText = await Clipboard.Default.GetTextAsync();
            if (string.IsNullOrWhiteSpace(clipText))
            {
                await DisplayAlertAsync(loc["Common_Warning"], loc["Scan_InvalidPayload"], loc["Common_Ok"]);
                await ResumeScannerAsync();
                return;
            }

            EntManualPayload.Text = clipText;
            await ProcessRawPayloadAsync(clipText);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(loc["Common_Error"], ex.Message, loc["Common_Ok"]);
            await ResumeScannerAsync();
        }
    }

    private async void BtnDecodeManual_Clicked(object? sender, EventArgs e)
    {
        if (!_scanGate.TryAcquire())
            return;

        UnmountCameraView();
        await ProcessRawPayloadAsync(EntManualPayload.Text);
    }

    private async Task ProcessRawPayloadAsync(string? rawText)
    {
        var loc = LocalizationService.Instance;
        BusySpinner.IsVisible = true;
        BusySpinner.IsRunning = true;
        var ct = _pageCts?.Token ?? CancellationToken.None;
        try
        {
            var imported = await RoutineShareService.Instance.ImportRoutineFromPayloadAsync(rawText, ct);
            if (ct.IsCancellationRequested || !_isPageVisible)
                return;

            if (imported == null)
            {
                await DisplayAlertAsync(loc["Common_Warning"], loc["Scan_InvalidPayload"], loc["Common_Ok"]);
                await ResumeScannerAsync();
                return;
            }

            _pendingRoutine = imported;
            LblPreviewName.Text = imported.Name;
            LblPreviewSummary.Text = loc.Format("Share_RoutineSummary", imported.Exercises.Count, imported.RestingTime);
            BindableLayout.SetItemsSource(PreviewExercisesList, imported.Exercises);

            ScannerSection.IsVisible = false;
            PreviewSection.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(loc["Common_Error"], ex.Message, loc["Common_Ok"]);
            await ResumeScannerAsync();
        }
        finally
        {
            BusySpinner.IsRunning = false;
            BusySpinner.IsVisible = false;
        }
    }

    private async void BtnSaveImported_Clicked(object? sender, EventArgs e)
    {
        if (_isSaving || _pendingRoutine == null)
            return;

        _isSaving = true;
        BtnSaveImported.IsEnabled = false;
        var loc = LocalizationService.Instance;
        try
        {
            var routineToSave = _pendingRoutine;
            await RoutinesController.Instance.SaveOrUpdateRoutineAsync(routineToSave);
            _ = GifCacheService.Instance.PreloadRoutineGifsAsync(routineToSave);

            await DisplayAlertAsync(loc["Common_Success"], loc.Format("Scan_ImportSuccess", routineToSave.Name), loc["Common_Ok"]);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(loc["Common_Error"], ex.Message, loc["Common_Ok"]);
        }
        finally
        {
            _isSaving = false;
            BtnSaveImported.IsEnabled = true;
        }
    }

    private async void BtnScanAgain_Clicked(object? sender, EventArgs e)
    {
        _pendingRoutine = null;
        PreviewSection.IsVisible = false;
        ScannerSection.IsVisible = true;
        await ResumeScannerAsync();
    }

    private async Task ResumeScannerAsync()
    {
        _scanGate.Reset();
        if (_isPageVisible && _pendingRoutine == null)
        {
            await MountAndStartCameraIfPermittedAsync();
        }
    }
}
