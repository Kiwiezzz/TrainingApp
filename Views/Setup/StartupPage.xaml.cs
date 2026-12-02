using System;
using TrainingApp.Controllers;
using TrainingApp.Services;

namespace TrainingApp.Views.Setup;

public partial class StartupPage : ContentPage
{
    public StartupPage()
    {
        InitializeComponent();
        UpdateLanguageButtons();
    }

    private void UpdateLanguageButtons()
    {
        bool isEs = LocalizationService.Instance.IsSpanish;
        BtnLangEs.BackgroundColor = isEs ? Color.FromArgb("#896CFE") : Color.FromArgb("#333333");
        BtnLangEs.TextColor = Colors.White;
        BtnLangEn.BackgroundColor = !isEs ? Color.FromArgb("#896CFE") : Color.FromArgb("#333333");
        BtnLangEn.TextColor = Colors.White;
    }

    private void BtnLangEs_Clicked(object? sender, EventArgs e)
    {
        LocalizationService.Instance.SetLanguage("es");
        UpdateLanguageButtons();
    }

    private void BtnLangEn_Clicked(object? sender, EventArgs e)
    {
        LocalizationService.Instance.SetLanguage("en");
        UpdateLanguageButtons();
    }

    private async void Button_Clicked(object? sender, EventArgs e)
    {
        BtnContinue.IsEnabled = false;

        if (UserData.Instance.UserCreated)
        {
            App.ChangeToAppShell();
        }
        else
        {
            await Navigation.PushAsync(new GenderPage());
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        BtnContinue.IsEnabled = true;
        UpdateLanguageButtons();
    }
}
