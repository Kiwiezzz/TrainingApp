using System;
using TrainingApp.Controllers;
using TrainingApp.Enums;
using TrainingApp.Services;

namespace TrainingApp.Views.Setup;

public partial class LevelPage : ContentPage
{
    private Button? _selectedButton;
    private readonly UserData userdata = UserData.Instance;
    private UserLevel userLevel;
    private bool pressedBtn;

    public LevelPage()
    {
        InitializeComponent();
    }

    private async void Button_Clicked(object? sender, EventArgs e)
    {
        if (pressedBtn)
        {
            BtnContinue.IsEnabled = false;
            userdata.SaveLevelData(userLevel);
            await Navigation.PushAsync(new ProfilePage());
        }
        else
        {
            var loc = LocalizationService.Instance;
            await DisplayAlertAsync(loc["Common_Validation"], loc["Setup_LevelValidation"], loc["Common_Ok"]);
        }
    }

    private void OnLevelButtonClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button) return;

        pressedBtn = true;
        if (_selectedButton != null && Application.Current != null)
        {
            _selectedButton.BackgroundColor = (Color)Application.Current.Resources["LightPurple"];
            _selectedButton.TextColor = Colors.White;
        }

        if (Application.Current != null)
        {
            button.BackgroundColor = (Color)Application.Current.Resources["LimeGreen"];
            button.TextColor = (Color)Application.Current.Resources["Black"];
        }
        _selectedButton = button;

        if (btnPrin.Id == button.Id)
            userLevel = UserLevel.Beginner;
        else if (btnInt.Id == button.Id)
            userLevel = UserLevel.Intermediate;
        else if (btnAvan.Id == button.Id)
            userLevel = UserLevel.Professional;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        BtnContinue.IsEnabled = true;
    }
}
