using System;
using System.IO;
using TrainingApp.Controllers;
using TrainingApp.Services;

namespace TrainingApp.Views.AppShell;

public partial class SettingsPage : ContentPage
{
    private bool _suppressControlEvents;
    private bool _isPickingAudio;

    public SettingsPage()
    {
        InitializeComponent();
        RefreshAllControls();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LocalizationService.Instance.OnLanguageChanged -= RefreshAllControls;
        LocalizationService.Instance.OnLanguageChanged += RefreshAllControls;
        RefreshAllControls();
    }

    protected override void OnDisappearing()
    {
        LocalizationService.Instance.OnLanguageChanged -= RefreshAllControls;
        RestSoundService.Instance.StopCurrent();
        base.OnDisappearing();
    }

    private void RefreshAllControls()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _suppressControlEvents = true;
            try
            {
                var loc = LocalizationService.Instance;
                var settings = AppSettingsService.Instance;

                bool isEs = loc.IsSpanish;
                BtnLangEs.BackgroundColor = isEs ? Color.FromArgb("#896CFE") : Color.FromArgb("#E8E4F8");
                BtnLangEs.TextColor = isEs ? Colors.White : Colors.Black;
                BtnLangEn.BackgroundColor = !isEs ? Color.FromArgb("#896CFE") : Color.FromArgb("#E8E4F8");
                BtnLangEn.TextColor = !isEs ? Colors.White : Colors.Black;

                SwSoundEnabled.IsToggled = settings.RestSoundEnabled;
                SldVolume.Value = settings.RestSoundVolume;
                UpdateVolumeLabel(settings.RestSoundVolume);

                BuildBuiltInToneRows();
                UpdateCustomAudioSection();
            }
            finally
            {
                _suppressControlEvents = false;
            }
        });
    }

    private void UpdateVolumeLabel(double volume)
    {
        int pct = (int)Math.Round(Math.Clamp(volume, 0.1, 1.0) * 100);
        LblVolume.Text = LocalizationService.Instance.Format("Settings_SoundVolumeLabel", pct);
    }

    private void BuildBuiltInToneRows()
    {
        TonesStack.Children.Clear();
        var loc = LocalizationService.Instance;
        string selectedKey = AppSettingsService.Instance.SelectedSoundKey;

        foreach (var tone in AppSettingsService.BuiltInSounds)
        {
            bool isSelected = string.Equals(selectedKey, tone.Key, StringComparison.Ordinal);

            var rowGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 8
            };

            var selectBtn = new Button
            {
                Text = (isSelected ? "✓ " : string.Empty) + loc[tone.LabelKey],
                FontSize = 13,
                FontAttributes = isSelected ? FontAttributes.Bold : FontAttributes.None,
                CornerRadius = 14,
                HeightRequest = 40,
                MinimumHeightRequest = 0,
                MinimumWidthRequest = 0,
                HorizontalOptions = LayoutOptions.Fill,
                BackgroundColor = isSelected ? Color.FromArgb("#896CFE") : Color.FromArgb("#EFEBF9"),
                TextColor = isSelected ? Colors.White : Colors.Black,
                CommandParameter = tone.Key
            };
            selectBtn.Clicked += BtnSelectTone_Clicked;

            var previewBtn = new Button
            {
                Text = "▶ " + loc["Settings_TestSound"],
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 14,
                HeightRequest = 40,
                MinimumHeightRequest = 0,
                MinimumWidthRequest = 0,
                Padding = new Thickness(12, 0),
                BackgroundColor = Color.FromArgb("#E2F163"),
                TextColor = Colors.Black,
                CommandParameter = tone.Key
            };
            previewBtn.Clicked += BtnPreviewTone_Clicked;

            rowGrid.Add(selectBtn, 0, 0);
            rowGrid.Add(previewBtn, 1, 0);
            TonesStack.Children.Add(rowGrid);
        }
    }

    private void UpdateCustomAudioSection()
    {
        var loc = LocalizationService.Instance;
        var settings = AppSettingsService.Instance;
        bool hasCustom = !string.IsNullOrWhiteSpace(settings.CustomSoundPath) && File.Exists(settings.CustomSoundPath);
        bool isCustomSelected = string.Equals(settings.SelectedSoundKey, AppSettingsService.SoundCustom, StringComparison.Ordinal) && hasCustom;

        CustomAudioCard.Stroke = isCustomSelected ? Color.FromArgb("#896CFE") : Color.FromArgb("#ACACAC");
        CustomAudioCard.StrokeThickness = isCustomSelected ? 2 : 1;
        BtnPreviewCustom.IsVisible = hasCustom;

        if (hasCustom)
        {
            string displayFile = string.IsNullOrWhiteSpace(settings.CustomSoundName)
                ? Path.GetFileName(settings.CustomSoundPath)
                : settings.CustomSoundName;
            LblCustomAudioName.Text = (isCustomSelected ? "✓ " : string.Empty) + loc.Format("Settings_ToneCustomSubtitle", displayFile);
        }
        else
        {
            LblCustomAudioName.Text = loc["Settings_ChooseCustomAudio"];
        }
    }

    private void BtnLangEs_Clicked(object? sender, EventArgs e)
    {
        LocalizationService.Instance.SetLanguage("es");
        RoutinesController.Instance.NotifyLocalizationChanged();
    }

    private void BtnLangEn_Clicked(object? sender, EventArgs e)
    {
        LocalizationService.Instance.SetLanguage("en");
        RoutinesController.Instance.NotifyLocalizationChanged();
    }

    private void SwSoundEnabled_Toggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressControlEvents) return;
        AppSettingsService.Instance.RestSoundEnabled = e.Value;
        if (!e.Value)
        {
            RestSoundService.Instance.StopCurrent();
        }
    }

    private void SldVolume_ValueChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_suppressControlEvents) return;
        AppSettingsService.Instance.RestSoundVolume = e.NewValue;
        UpdateVolumeLabel(AppSettingsService.Instance.RestSoundVolume);
    }

    private async void BtnSelectTone_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string key)
        {
            AppSettingsService.Instance.SelectedSoundKey = key;
            BuildBuiltInToneRows();
            UpdateCustomAudioSection();
            await RestSoundService.Instance.PreviewSoundAsync(key);
        }
    }

    private async void BtnPreviewTone_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string key)
        {
            await RestSoundService.Instance.PreviewSoundAsync(key);
        }
    }

    private async void BtnPreviewCustom_Clicked(object? sender, EventArgs e)
    {
        AppSettingsService.Instance.SelectedSoundKey = AppSettingsService.SoundCustom;
        BuildBuiltInToneRows();
        UpdateCustomAudioSection();
        await RestSoundService.Instance.PreviewSoundAsync(AppSettingsService.SoundCustom);
    }

    private async void BtnPickCustomAudio_Clicked(object? sender, EventArgs e)
    {
        if (_isPickingAudio) return;
        _isPickingAudio = true;
        var loc = LocalizationService.Instance;
        try
        {
            var audioFileTypes = new FilePickerFileType(new System.Collections.Generic.Dictionary<DevicePlatform, System.Collections.Generic.IEnumerable<string>>
            {
                { DevicePlatform.Android, new[] { "audio/*" } },
                { DevicePlatform.iOS, new[] { "public.audio" } },
                { DevicePlatform.MacCatalyst, new[] { "public.audio" } },
                { DevicePlatform.WinUI, new[] { ".mp3", ".wav", ".m4a", ".ogg" } }
            });

            var result = await FilePicker.PickAsync(new PickOptions
            {
                FileTypes = audioFileTypes,
                PickerTitle = loc["Settings_PickAudioTitle"]
            });

            if (result == null)
                return;

            string ext = Path.GetExtension(result.FileName);
            if (string.IsNullOrWhiteSpace(ext)) ext = ".mp3";

            string persistentPath = Path.Combine(FileSystem.AppDataDirectory, $"custom_rest_sound_{Guid.NewGuid():N}{ext}");
            string previousPath = AppSettingsService.Instance.CustomSoundPath;

            RestSoundService.Instance.StopCurrent();

            await using (var src = await result.OpenReadAsync())
            await using (var dst = File.Create(persistentPath))
            {
                await src.CopyToAsync(dst);
            }

            if (!string.IsNullOrWhiteSpace(previousPath) &&
                previousPath.StartsWith(FileSystem.AppDataDirectory, StringComparison.OrdinalIgnoreCase) &&
                File.Exists(previousPath))
            {
                try { File.Delete(previousPath); } catch { }
            }

            AppSettingsService.Instance.CustomSoundPath = persistentPath;
            AppSettingsService.Instance.CustomSoundName = result.FileName;
            AppSettingsService.Instance.SelectedSoundKey = AppSettingsService.SoundCustom;

            BuildBuiltInToneRows();
            UpdateCustomAudioSection();
            await RestSoundService.Instance.PreviewSoundAsync(AppSettingsService.SoundCustom);
            await DisplayAlertAsync(loc["Common_Success"], loc["Settings_CustomAudioSaved"], loc["Common_Ok"]);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(loc["Common_Error"], loc.Format("Settings_CustomAudioError", ex.Message), loc["Common_Ok"]);
        }
        finally
        {
            _isPickingAudio = false;
        }
    }
}
