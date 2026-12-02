using System;
using System.IO;
using System.Text.RegularExpressions;
using TrainingApp.Controllers;
using TrainingApp.Services;

namespace TrainingApp.Views.Setup
{
    public partial class ProfilePage : ContentPage
    {
        private readonly UserData user = UserData.Instance;

        public ProfilePage()
        {
            InitializeComponent();
            BindingContext = user.User;
            ReloadImage();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            UserData.Instance.OnUserUpdate -= ReloadImage;
            UserData.Instance.OnUserUpdate += ReloadImage;
            ReloadImage();
        }

        protected override void OnDisappearing()
        {
            UserData.Instance.OnUserUpdate -= ReloadImage;
            base.OnDisappearing();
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
                    await using (var sourceStream = await result.OpenReadAsync())
                    await using (var destStream = File.Create(persistentPath))
                    {
                        await sourceStream.CopyToAsync(destStream);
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
            if (string.IsNullOrWhiteSpace(user.User.UserIconPath) || !File.Exists(user.User.UserIconPath))
            {
                ProfileImage.Source = "profileicon.png";
            }
            else
            {
                ProfileImage.Source = ImageSource.FromFile(user.User.UserIconPath);
            }
        }

        private void OnTextChanged(object? sender, TextChangedEventArgs e)
        {
            if (sender is Entry entry)
            {
                string? newText = e.NewTextValue;
                if (!string.IsNullOrEmpty(newText) && !Regex.IsMatch(newText, @"^[\p{L}\s]*$"))
                {
                    entry.Text = e.OldTextValue ?? string.Empty;
                }
            }
        }

        private async void Button_Clicked(object? sender, EventArgs e)
        {
            var loc = LocalizationService.Instance;
            if (string.IsNullOrWhiteSpace(EntName.Text) ||
                string.IsNullOrWhiteSpace(EntNick.Text) ||
                string.IsNullOrWhiteSpace(EntEmail.Text))
            {
                await DisplayAlertAsync(loc["Common_Error"], loc["Setup_ProfileMissingData"], loc["Common_Ok"]);
                return;
            }

            if (!UserData.IsValidPersonName(EntName.Text))
            {
                await DisplayAlertAsync(loc["Common_Validation"], loc["Profile_InvalidName"], loc["Common_Ok"]);
                return;
            }

            if (!UserData.IsValidEmail(EntEmail.Text))
            {
                await DisplayAlertAsync(loc["Common_Validation"], loc["Profile_InvalidEmail"], loc["Common_Ok"]);
                return;
            }

            user.SaveProfileData(EntName.Text, EntNick.Text, EntEmail.Text);
            App.ChangeToAppShell();
        }
    }
}
