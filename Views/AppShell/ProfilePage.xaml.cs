using System;
using System.IO;
using TrainingApp.Controllers;
using TrainingApp.Models;
using TrainingApp.Services;

namespace TrainingApp.Views.AppShell;

public partial class ProfilePage : ContentPage
{
    private readonly User user = UserData.Instance.User;
    private bool btnProg;
    private bool boolEdit;

    public ProfilePage()
    {
        InitializeComponent();
        BindingContext = user;

        EntPeso.IsReadOnly = true;
        EntEdad.IsReadOnly = true;
        EntAltura.IsReadOnly = true;
        EntName.IsReadOnly = true;
        EntNick.IsReadOnly = true;
        EntEmail.IsReadOnly = true;

        ReloadImage();
        UpdateProgressButtonText();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        UserData.Instance.OnUserUpdate -= ReloadImage;
        UserData.Instance.OnUserUpdate += ReloadImage;
        LocalizationService.Instance.OnLanguageChanged -= UpdateProgressButtonText;
        LocalizationService.Instance.OnLanguageChanged += UpdateProgressButtonText;
        ReloadImage();
        UpdateProgressButtonText();
    }

    protected override void OnDisappearing()
    {
        UserData.Instance.OnUserUpdate -= ReloadImage;
        LocalizationService.Instance.OnLanguageChanged -= UpdateProgressButtonText;
        base.OnDisappearing();
    }

    private void UpdateProgressButtonText()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            btnEditProgress.Text = btnProg
                ? LocalizationService.Instance["Profile_SaveProgress"]
                : LocalizationService.Instance["Profile_EditProgress"];
        });
    }

    private async void OnChangeImageClicked(object? sender, EventArgs e)
    {
        var loc = LocalizationService.Instance;
        try
        {
            var result = await FilePicker.PickAsync(new PickOptions
            {
                FileTypes = FilePickerFileType.Images,
                PickerTitle = loc["Profile_PickImageTitle"]
            });

            if (result != null)
            {
                string ext = Path.GetExtension(result.FileName);
                if (string.IsNullOrWhiteSpace(ext)) ext = ".png";

                string persistentPath = Path.Combine(FileSystem.AppDataDirectory, $"profile_{Guid.NewGuid():N}{ext}");
                string previousPath = user.UserIconPath;

                await using (var sourceStream = await result.OpenReadAsync())
                await using (var destStream = File.Create(persistentPath))
                {
                    await sourceStream.CopyToAsync(destStream);
                }

                if (!string.IsNullOrEmpty(previousPath) &&
                    previousPath.StartsWith(FileSystem.AppDataDirectory, StringComparison.OrdinalIgnoreCase) &&
                    File.Exists(previousPath))
                {
                    try { File.Delete(previousPath); } catch { }
                }

                UserData.Instance.SaveIconData(persistentPath);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(loc["Common_Error"], loc.Format("Profile_ImageError", ex.Message), loc["Common_Ok"]);
        }
    }

    public void ReloadImage()
    {
        if (string.IsNullOrWhiteSpace(user.UserIconPath) || !File.Exists(user.UserIconPath))
        {
            ProfileImage.Source = "profiledefault.png";
        }
        else
        {
            ProfileImage.Source = ImageSource.FromFile(user.UserIconPath);
        }
    }

    private async void EditProgress_Clicked(object? sender, EventArgs e)
    {
        var loc = LocalizationService.Instance;
        if (btnProg)
        {
            EntEdad.TextColor = Colors.Black;
            EntAltura.TextColor = Colors.Black;
            EntPeso.TextColor = Colors.Black;

            if (UserData.TryParseBodyMetrics(EntEdad.Text, EntAltura.Text, EntPeso.Text, out int age, out int height, out int weight, out string errorMsg))
            {
                UserData.Instance.SaveBodyData(age, height, weight);
                EntEdad.Text = age.ToString();
                EntAltura.Text = height.ToString();
                EntPeso.Text = weight.ToString();

                EntPeso.IsReadOnly = true;
                EntEdad.IsReadOnly = true;
                EntAltura.IsReadOnly = true;
                btnEditProgress.Text = loc["Profile_EditProgress"];
                btnProg = false;

                await DisplayAlertAsync(loc["Common_Success"], loc["Profile_ProgressUpdated"], loc["Common_Ok"]);
            }
            else
            {
                await DisplayAlertAsync(loc["Common_Validation"], errorMsg, loc["Common_Ok"]);
            }
        }
        else
        {
            EntPeso.IsReadOnly = false;
            EntEdad.IsReadOnly = false;
            EntAltura.IsReadOnly = false;
            btnEditProgress.Text = loc["Profile_SaveProgress"];
            btnProg = true;
        }
    }

    private async void Button_Clicked1(object? sender, EventArgs e)
    {
        var loc = LocalizationService.Instance;
        if (!boolEdit)
        {
            boolEdit = true;
            EntName.IsReadOnly = false;
            btnNick.IsEnabled = false;
            btnEmail.IsEnabled = false;
            btnEditProgress.IsEnabled = false;
            btnName.ImageSource = "disco.svg";
            EntName.Focus();
        }
        else
        {
            if (UserData.IsValidPersonName(EntName.Text))
            {
                boolEdit = false;
                btnName.ImageSource = "lapiz.svg";
                UserData.Instance.SaveProfileData(EntName.Text!, user.Username, user.Email);

                EntName.IsReadOnly = true;
                btnNick.IsEnabled = true;
                btnEmail.IsEnabled = true;
                btnEditProgress.IsEnabled = true;
            }
            else
            {
                await DisplayAlertAsync(loc["Common_Validation"], loc["Profile_InvalidName"], loc["Common_Ok"]);
            }
        }
    }

    private async void Button_Clicked2(object? sender, EventArgs e)
    {
        var loc = LocalizationService.Instance;
        if (!boolEdit)
        {
            boolEdit = true;
            EntNick.IsReadOnly = false;
            btnName.IsEnabled = false;
            btnEmail.IsEnabled = false;
            btnEditProgress.IsEnabled = false;
            btnNick.ImageSource = "disco.svg";
            EntNick.Focus();
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(EntNick.Text))
            {
                boolEdit = false;
                btnNick.ImageSource = "lapiz.svg";
                UserData.Instance.SaveProfileData(user.Name, EntNick.Text, user.Email);

                EntNick.IsReadOnly = true;
                btnName.IsEnabled = true;
                btnEmail.IsEnabled = true;
                btnEditProgress.IsEnabled = true;
            }
            else
            {
                await DisplayAlertAsync(loc["Common_Validation"], loc["Profile_EmptyUsername"], loc["Common_Ok"]);
            }
        }
    }

    private async void Button_Clicked3(object? sender, EventArgs e)
    {
        var loc = LocalizationService.Instance;
        if (!boolEdit)
        {
            boolEdit = true;
            EntEmail.IsReadOnly = false;
            btnName.IsEnabled = false;
            btnNick.IsEnabled = false;
            btnEditProgress.IsEnabled = false;
            btnEmail.ImageSource = "disco.svg";
            EntEmail.Focus();
        }
        else
        {
            if (UserData.IsValidEmail(EntEmail.Text))
            {
                boolEdit = false;
                btnEmail.ImageSource = "lapiz.svg";
                UserData.Instance.SaveProfileData(user.Name, user.Username, EntEmail.Text!);

                EntEmail.IsReadOnly = true;
                btnName.IsEnabled = true;
                btnNick.IsEnabled = true;
                btnEditProgress.IsEnabled = true;
            }
            else
            {
                await DisplayAlertAsync(loc["Common_Validation"], loc["Profile_InvalidEmail"], loc["Common_Ok"]);
            }
        }
    }
}
