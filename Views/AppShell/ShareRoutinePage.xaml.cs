using System;
using System.IO;
using System.Threading.Tasks;
using TrainingApp.Controllers;
using TrainingApp.Models;
using TrainingApp.Services;

namespace TrainingApp.Views.AppShell;

public partial class ShareRoutinePage : ContentPage
{
    private Routine? _routine;
    private string? _shareMessage;
    private string? _qrPreviewFilePath;
    private string? _qrCardFilePath;
    private bool _loaded;
    private bool _isBusy;

    public ShareRoutinePage()
    {
        InitializeComponent();
        _routine = RoutinesController.Instance.SharingRoutine?.Clone();
        RoutinesController.Instance.SharingRoutine = null;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_loaded)
        {
            _loaded = true;
            await PrepareQrAssetsAsync();
        }
    }

    private async Task PrepareQrAssetsAsync()
    {
        if (_routine == null)
        {
            BtnShareWhatsApp.IsEnabled = false;
            BtnShareImage.IsEnabled = false;
            BtnCopyLink.IsEnabled = false;
            return;
        }

        var loc = LocalizationService.Instance;
        LblRoutineName.Text = _routine.Name;
        LblRoutineSummary.Text = loc.Format("Share_RoutineSummary", _routine.Exercises.Count, _routine.RestingTime);

        QrSpinner.IsVisible = true;
        QrSpinner.IsRunning = true;
        try
        {
            var targetRoutine = _routine;
            string token = RoutineShareService.Instance.EncodeRoutineToken(targetRoutine);
            _shareMessage = RoutineShareService.Instance.BuildWhatsAppMessage(targetRoutine);
            EntShareCode.Text = token;

            string safeId = GifCacheService.SanitizeCacheId(targetRoutine.Id, targetRoutine.Name);
            string cacheDir = FileSystem.CacheDirectory;
            Directory.CreateDirectory(cacheDir);

            string previewPath = Path.Combine(cacheDir, $"qr_view_{safeId}.png");
            string cardPath = Path.Combine(cacheDir, $"qr_card_{safeId}.png");

            var (rawPng, cardPng) = await Task.Run(() =>
            {
                byte[] raw = RoutineShareService.Instance.GenerateQrPngBytes(targetRoutine, pixelsPerModule: 10);
                byte[] card = RoutineShareService.Instance.GenerateShareableQrCardPngBytes(targetRoutine);
                return (raw, card);
            });

            await File.WriteAllBytesAsync(previewPath, rawPng);
            await File.WriteAllBytesAsync(cardPath, cardPng);

            _qrPreviewFilePath = previewPath;
            _qrCardFilePath = cardPath;
            ImgQrCode.Source = ImageSource.FromFile(previewPath);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(loc["Common_Error"], ex.Message, loc["Common_Ok"]);
        }
        finally
        {
            QrSpinner.IsRunning = false;
            QrSpinner.IsVisible = false;
        }
    }

    private async void BtnShareWhatsApp_Clicked(object? sender, EventArgs e)
    {
        if (_isBusy || _routine == null) return;
        _isBusy = true;
        try
        {
            string textToShare = !string.IsNullOrWhiteSpace(_shareMessage)
                ? _shareMessage
                : RoutineShareService.Instance.BuildWhatsAppMessage(_routine);

            // Abre directamente la hoja emergente nativa del sistema (Copiar, WhatsApp, Telegram, Mensajes, etc.)
            await Share.Default.RequestAsync(new ShareTextRequest
            {
                Title = _routine.Name,
                Text = textToShare
            });
        }
        catch (Exception ex)
        {
            var loc = LocalizationService.Instance;
            await DisplayAlertAsync(loc["Common_Error"], ex.Message, loc["Common_Ok"]);
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async void BtnShareImage_Clicked(object? sender, EventArgs e)
    {
        if (_isBusy || _routine == null) return;
        _isBusy = true;
        try
        {
            if (string.IsNullOrWhiteSpace(_qrCardFilePath) || !File.Exists(_qrCardFilePath))
            {
                await PrepareQrAssetsAsync();
            }

            if (!string.IsNullOrWhiteSpace(_qrCardFilePath) && File.Exists(_qrCardFilePath))
            {
                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = _routine.Name,
                    File = new ShareFile(_qrCardFilePath, "image/png")
                });
            }
        }
        catch (Exception ex)
        {
            var loc = LocalizationService.Instance;
            await DisplayAlertAsync(loc["Common_Error"], ex.Message, loc["Common_Ok"]);
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async void BtnCopyLink_Clicked(object? sender, EventArgs e)
    {
        if (_isBusy || _routine == null) return;
        _isBusy = true;
        try
        {
            string message = !string.IsNullOrWhiteSpace(_shareMessage)
                ? _shareMessage
                : RoutineShareService.Instance.BuildWhatsAppMessage(_routine);
            await Clipboard.Default.SetTextAsync(message);
            var loc = LocalizationService.Instance;
            await DisplayAlertAsync(loc["Common_Success"], loc["Share_CopiedSuccess"], loc["Common_Ok"]);
        }
        catch (Exception ex)
        {
            var loc = LocalizationService.Instance;
            await DisplayAlertAsync(loc["Common_Error"], ex.Message, loc["Common_Ok"]);
        }
        finally
        {
            _isBusy = false;
        }
    }
}
